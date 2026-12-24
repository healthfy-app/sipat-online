using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// An order keeps when its company was let in for the first time: kept out before it ever came in, a company has its thirty
    /// days the day it does, and one let back in starts no others. Of the orders already there, an open door has let its company
    /// in, and so has a closed one whose company has a last day, or bought before any company had one: those go on as they are.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204160200_AddSiteOrderLetInAt")]
    public partial class AddSiteOrderLetInAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(name: "LetInAt", schema: "tenancy", table: "SiteOrders", type: "timestamp with time zone", nullable: true);

            // Entry: 2 is let in, 3 is kept out. The companies have a last day since the version 1.63.0, in production on the
            // 19th of December of 2026; the number of the migration that made it (20270124100000) is a place in the line, not a day
            migrationBuilder.Sql("""
                UPDATE tenancy."SiteOrders" AS bought
                SET "LetInAt" = bought."EntryAt"
                FROM tenancy."Tenants" AS company
                WHERE company."Id" = bought."OpenedCompanyId"
                  AND bought."RenewsCompanyId" IS NULL
                  AND (bought."Entry" = 2
                    OR (bought."Entry" = 3 AND (company."AccessUntil" IS NOT NULL OR bought."CreatedAt" < TIMESTAMPTZ '2026-12-19 15:30:00+00')));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropColumn(name: "LetInAt", schema: "tenancy", table: "SiteOrders");
    }
}
