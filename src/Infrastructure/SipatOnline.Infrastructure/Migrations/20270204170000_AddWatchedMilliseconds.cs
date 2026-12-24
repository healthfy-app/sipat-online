using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// How long each person watched of each video, kept beside the stretches it comes from. The function is what the
    /// database runs to fill the column, now for what is there and later on every save. Stretches it cannot read count as
    /// nothing watched: one of them does not stop the update of the whole table.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204170000_AddWatchedMilliseconds")]
    public partial class AddWatchedMilliseconds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE FUNCTION learning.watched_milliseconds(stretches text) RETURNS bigint
                LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE
                RETURN CASE WHEN stretches IS JSON ARRAY THEN (
                    SELECT COALESCE(SUM((stretch->>'EndMilliseconds')::bigint - (stretch->>'StartMilliseconds')::bigint), 0)::bigint
                    FROM jsonb_array_elements(stretches::jsonb) AS stretch
                ) ELSE 0 END;
                """);

            migrationBuilder.AddColumn<long>(name: "WatchedMilliseconds", schema: "learning", table: "LearningProgress", type: "bigint", nullable: false,
                computedColumnSql: "learning.watched_milliseconds(\"WatchedRangesJson\")", stored: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "WatchedMilliseconds", schema: "learning", table: "LearningProgress");
            migrationBuilder.Sql("DROP FUNCTION learning.watched_milliseconds(text);");
        }
    }
}
