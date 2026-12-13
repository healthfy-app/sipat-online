using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>What the operation filters the companies of the market by: their activity, capital, year of opening and people at work.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270120100000_AddMarketFigures")]
    public partial class AddMarketFigures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "Activity", schema: "tenancy", table: "MarketCompanies", type: "integer", nullable: true);
            migrationBuilder.AddColumn<long>(name: "Capital", schema: "tenancy", table: "MarketCompanies", type: "bigint", nullable: true);
            migrationBuilder.AddColumn<int>(name: "Employees", schema: "tenancy", table: "MarketCompanies", type: "integer", nullable: true);
            migrationBuilder.AddColumn<int>(name: "OpenedIn", schema: "tenancy", table: "MarketCompanies", type: "integer", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Activity", schema: "tenancy", table: "MarketCompanies");
            migrationBuilder.DropColumn(name: "Capital", schema: "tenancy", table: "MarketCompanies");
            migrationBuilder.DropColumn(name: "Employees", schema: "tenancy", table: "MarketCompanies");
            migrationBuilder.DropColumn(name: "OpenedIn", schema: "tenancy", table: "MarketCompanies");
        }
    }
}
