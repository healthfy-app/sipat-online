using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The orders of the site are looked for by the company they opened, by the one they renew, by the CNPJ of who bought and
    /// by the charge the bank speaks of, and only the day they were made had an index: each of those read the whole table.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204120200_AddSiteOrderIndexes")]
    public partial class AddSiteOrderIndexes : Migration
    {
        private static readonly string[] Columns = ["ChargeId", "Cnpj", "OpenedCompanyId", "RenewsCompanyId"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var column in Columns)
                migrationBuilder.CreateIndex(name: $"IX_SiteOrders_{column}", schema: "tenancy", table: "SiteOrders", column: column);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var column in Columns)
                migrationBuilder.DropIndex(name: $"IX_SiteOrders_{column}", schema: "tenancy", table: "SiteOrders");
        }
    }
}
