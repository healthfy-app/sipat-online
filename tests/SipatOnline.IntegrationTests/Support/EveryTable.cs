using Microsoft.EntityFrameworkCore;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>What every table of the server holds, one line each: two equal readings say that nothing was written between them.</summary>
internal static class EveryTable
{
    public static Task<List<string>> HoldsAsync(TrainingAudienceScenario scenario) => CatalogCalls.QueryAsync(scenario, db => db.Database.SqlQueryRaw<string>("""
        SELECT table_schema || '.' || table_name || ' ' || md5(query_to_xml(
            format('SELECT kept::text AS line FROM %I.%I AS kept ORDER BY 1', table_schema, table_name), true, false, '')::text) AS "Value"
        FROM information_schema.tables
        WHERE table_type = 'BASE TABLE' AND table_schema NOT IN ('pg_catalog', 'information_schema')
        ORDER BY 1
        """).ToListAsync());
}
