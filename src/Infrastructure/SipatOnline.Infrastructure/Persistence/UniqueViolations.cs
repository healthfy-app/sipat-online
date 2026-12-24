using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace SipatOnline.Infrastructure.Persistence;

/// <summary>Two requests saved the same thing at the same moment, and it can only be there once: the second one hears it here.</summary>
public static class UniqueViolations
{
    /// <param name="exception">What the save failed with; anything else that made it fail is not this.</param>
    /// <param name="constraint">Only when it is this index that refused; null, whichever it is.</param>
    public static bool IsUniqueViolation(this DbUpdateException exception, string? constraint = null) =>
        exception.InnerException is PostgresException violation && violation.IsUniqueViolation(constraint);

    /// <summary>The same, of an update sent on its own, which fails with the database's own error.</summary>
    public static bool IsUniqueViolation(this PostgresException exception, string? constraint = null) =>
        exception.SqlState == PostgresErrorCodes.UniqueViolation && (constraint is null || exception.ConstraintName == constraint);
}
