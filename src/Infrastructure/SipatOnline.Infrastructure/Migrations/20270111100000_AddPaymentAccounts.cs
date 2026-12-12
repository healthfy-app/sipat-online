using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The account that charges for the site, typed by the operation and sealed with a key that is not here; and until when the
    /// charge of each order can be paid.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270111100000_AddPaymentAccounts")]
    public partial class AddPaymentAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ChargeUntil",
                schema: "tenancy",
                table: "SiteOrders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PaymentAccounts",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Seal = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ConnectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentAccounts", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PaymentAccounts", schema: "tenancy");
            migrationBuilder.DropColumn(name: "ChargeUntil", schema: "tenancy", table: "SiteOrders");
        }
    }
}
