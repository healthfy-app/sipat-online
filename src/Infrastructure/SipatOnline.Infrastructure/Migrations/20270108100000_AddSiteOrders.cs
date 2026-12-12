using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The purchases made on the site, from the charge to the company they open.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270108100000_AddSiteOrders")]
    public partial class AddSiteOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiteOrders",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Plan = table.Column<int>(type: "integer", nullable: false),
                    People = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Cnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    Company = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Key = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    ChargeId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ChargePageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    BoletoUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PixCode = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PaidAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OpenedCompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    MailDueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    MailAttempts = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteOrders", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SiteOrders_CreatedAt",
                schema: "tenancy",
                table: "SiteOrders",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SiteOrders_MailDueAt",
                schema: "tenancy",
                table: "SiteOrders",
                column: "MailDueAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "SiteOrders", schema: "tenancy");
        }
    }
}
