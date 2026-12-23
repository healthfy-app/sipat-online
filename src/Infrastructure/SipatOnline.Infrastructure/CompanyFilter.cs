using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Infrastructure;

/// <summary>
/// The global company filter. A request that belongs to a company sees, in every table with a company column, only that
/// company's rows and, where the column is optional, the platform's rows (the ones with no company). The operation and
/// the work in the background have no company and see every row. The filters written by hand stay until each module
/// moves (phase 3): filtering twice gives the same rows.
/// </summary>
public static class CompanyFilter
{
    /// <summary>The filter's name. Only <see cref="AcrossCompanies{T}"/> turns it off.</summary>
    public const string Name = "Tenant";

    /// <summary>The company columns, in the order they are looked for.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["TenantId", "OwnerTenantId"];

    /// <summary>Tables with a company column that stay without the filter, and why.</summary>
    public static IReadOnlyDictionary<Type, string> LeftOut { get; } = new Dictionary<Type, string>
    {
        [typeof(PlatformIdentityUser)] = "a sign-in looks the person up before it checks the person's company against the address's",
    };

    /// <summary>Puts the filter on every table of the model that has a company column, except the ones left out.</summary>
    public static void Apply(ModelBuilder builder, PlatformDbContext context)
    {
        foreach (var entity in builder.Model.GetEntityTypes().Where(item => item.BaseType is null && !item.IsOwned()).ToList())
        {
            if (LeftOut.ContainsKey(entity.ClrType) || Column(entity) is not { } column) continue;
            builder.Entity(entity.ClrType).HasQueryFilter(Name, Filter(entity.ClrType, column, context));
        }
    }

    /// <summary>
    /// The query reads every company. Only for the closed list of queries that need other companies' rows on purpose
    /// (CompanyFilterExceptionsTests): a list of what is private to the others, a key unique on the whole platform.
    /// </summary>
    public static IQueryable<T> AcrossCompanies<T>(this IQueryable<T> query) where T : class =>
        query.IgnoreQueryFilters([Name]);

    /// <summary>
    /// The rows of one company, for the operation acting inside it. The operation has no company of its own, so the global
    /// filter lets every row through: this is how its work stays inside the company it chose. Inside a company's own
    /// request it filters the same rows twice.
    /// </summary>
    public static IQueryable<T> OfCompany<T>(this IQueryable<T> query, Guid companyId) where T : class
    {
        var property = typeof(T).GetProperty(Columns[0])
            ?? throw new InvalidOperationException($"{typeof(T).Name} has no company column.");
        var row = Expression.Parameter(typeof(T), "row");
        Expression column = Expression.Property(row, property);
        // read from an object, so the query is parameterized and its plan is shared by every company
        Expression company = Expression.Property(Expression.Constant(new ChosenCompany(companyId)), nameof(ChosenCompany.Id));
        if (column.Type != typeof(Guid)) company = Expression.Convert(company, column.Type);
        return query.Where(Expression.Lambda<Func<T, bool>>(Expression.Equal(column, company), row));
    }

    /// <summary>The rows of no company: the platform's own, made by the operation.</summary>
    public static IQueryable<T> OfThePlatform<T>(this IQueryable<T> query) where T : class => query.Where(HasCompany<T>(false));

    /// <summary>The rows a company owns, whichever it is, in a table that also keeps the platform's.</summary>
    public static IQueryable<T> OfAnyCompany<T>(this IQueryable<T> query) where T : class => query.Where(HasCompany<T>(true));

    /// <summary>
    /// The rows of the companies of a scope: every row for every company, or the rows of its companies only. With the
    /// filter off (<see cref="PlatformDbContext.AcrossCompanies"/>) this is what keeps a page of many companies to its own.
    /// </summary>
    public static IQueryable<T> InScope<T>(this IQueryable<T> query, SipatOnline.BuildingBlocks.Application.CompanyScope scope) where T : class
    {
        if (scope.Companies is null) return query;
        var property = typeof(T).GetProperty(Columns[0]);
        var type = property?.PropertyType;
        if (type != typeof(Guid) && type != typeof(Guid?)) throw new InvalidOperationException($"{typeof(T).Name} has no company column.");
        var row = Expression.Parameter(typeof(T), "row");
        // read from an object, so the query is parameterized and its plan is shared by every set of companies; a row of
        // no company (an optional column left empty) is of no company of the scope
        var chosen = new ChosenCompanies([.. scope.Companies], [.. scope.Companies.Select(company => (Guid?)company)]);
        var companies = Expression.Property(Expression.Constant(chosen), type == typeof(Guid) ? nameof(ChosenCompanies.Ids) : nameof(ChosenCompanies.Optional));
        var contains = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [type!], companies, Expression.Property(row, property!));
        return query.Where(Expression.Lambda<Func<T, bool>>(contains, row));
    }

    private static Expression<Func<T, bool>> HasCompany<T>(bool has) where T : class
    {
        var property = typeof(T).GetProperty(Columns[0]);
        if (property?.PropertyType != typeof(Guid?)) throw new InvalidOperationException($"{typeof(T).Name} has no optional company column.");
        var row = Expression.Parameter(typeof(T), "row");
        var none = Expression.Constant(null, typeof(Guid?));
        var column = Expression.Property(row, property);
        return Expression.Lambda<Func<T, bool>>(has ? Expression.NotEqual(column, none) : Expression.Equal(column, none), row);
    }

    /// <summary>The company column of a table: the first of <see cref="Columns"/> it has, holding a Guid.</summary>
    public static IReadOnlyProperty? Column(IReadOnlyEntityType entity) =>
        Columns.Select(entity.FindProperty)
            .FirstOrDefault(property => property is not null && (property.ClrType == typeof(Guid) || property.ClrType == typeof(Guid?)));

    /// <summary>row => no company || row.column == company, and for an optional column also || row.column == null.</summary>
    private static LambdaExpression Filter(Type type, IReadOnlyProperty column, PlatformDbContext context)
    {
        var row = Expression.Parameter(type, "row");
        var company = Expression.Property(
            Expression.Constant(context, typeof(PlatformDbContext)),
            typeof(PlatformDbContext).GetProperty(nameof(PlatformDbContext.CurrentCompanyId), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!);
        Expression value = column.PropertyInfo is { } property
            ? Expression.Property(row, property)
            : Expression.Call(typeof(EF), nameof(EF.Property), [column.ClrType], row, Expression.Constant(column.Name));
        if (value.Type != typeof(Guid?)) value = Expression.Convert(value, typeof(Guid?));
        var none = Expression.Constant(null, typeof(Guid?));
        Expression body = Expression.OrElse(Expression.Equal(company, none), Expression.Equal(value, company));
        if (column.IsNullable) body = Expression.OrElse(body, Expression.Equal(value, none));
        return Expression.Lambda(body, row);
    }
}
