using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>An order paid by boleto: the slip itself, and whether the operation lets the company in before the bank tells of the payment.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270121100000_AddBoletoEntry")]
    public partial class AddBoletoEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "BoletoLine", schema: "tenancy", table: "SiteOrders", type: "character varying(60)", maxLength: 60, nullable: true);
            migrationBuilder.AddColumn<DateOnly>(name: "BoletoDueOn", schema: "tenancy", table: "SiteOrders", type: "date", nullable: true);
            migrationBuilder.AddColumn<bool>(name: "PaidByHand", schema: "tenancy", table: "SiteOrders", type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<int>(name: "Entry", schema: "tenancy", table: "SiteOrders", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "EntryAt", schema: "tenancy", table: "SiteOrders", type: "timestamp with time zone", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "BoletoLine", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "BoletoDueOn", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "PaidByHand", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "Entry", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "EntryAt", schema: "tenancy", table: "SiteOrders");
        }
    }
}
