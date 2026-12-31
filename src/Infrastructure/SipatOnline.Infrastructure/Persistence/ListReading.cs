using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Persistence;

/// <summary>A list put in the order of a column and cut into pages, always by the database.</summary>
public static class ListReading
{
    public static IOrderedQueryable<TRow> By<TRow, TKey>(this IQueryable<TRow> rows, Expression<Func<TRow, TKey>> column, bool descending) =>
        descending ? rows.OrderByDescending(column) : rows.OrderBy(column);

    /// <summary>The same by a name that may be missing: the rows without it come last, whatever the direction.</summary>
    public static IOrderedQueryable<TRow> ByOptional<TRow>(this IQueryable<TRow> rows, Expression<Func<TRow, string?>> name, bool descending)
    {
        var missing = Expression.Lambda<Func<TRow, bool>>(Expression.Equal(name.Body, Expression.Constant(null, typeof(string))), name.Parameters);
        var placed = rows.OrderBy(missing);
        return descending ? placed.ThenByDescending(name) : placed.ThenBy(name);
    }

    /// <summary>The page of these rows, with how many there are in all. What is shown of a row is read only for the ones of the page.</summary>
    public static async Task<Page<TShown>> PageAsync<TRow, TShown>(
        this IOrderedQueryable<TRow> rows, PageRequest page, Expression<Func<TRow, TShown>> shown, CancellationToken cancellationToken)
    {
        var total = await rows.CountAsync(cancellationToken);
        return page.Of(total <= page.Offset ? [] : await rows.Skip(page.Offset).Take(page.Limit).Select(shown).ToListAsync(cancellationToken), total);
    }
}
