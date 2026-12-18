using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The company an order renews, and what that company had before the renewal reopened it: the date, the plan and the
    /// limit of people, to give back if the renewal is kept out or given back, and the date it gave. Null in every order there is.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270124110000_AddSiteOrderRenewal")]
    public partial class AddSiteOrderRenewal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(name: "RenewsCompanyId", schema: "tenancy", table: "SiteOrders", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<DateOnly>(name: "PreviousAccessUntil", schema: "tenancy", table: "SiteOrders", type: "date", nullable: true);
            migrationBuilder.AddColumn<int>(name: "PreviousPlan", schema: "tenancy", table: "SiteOrders", type: "integer", nullable: true);
            migrationBuilder.AddColumn<int>(name: "PreviousPeople", schema: "tenancy", table: "SiteOrders", type: "integer", nullable: true);
            migrationBuilder.AddColumn<DateOnly>(name: "RenewedAccessUntil", schema: "tenancy", table: "SiteOrders", type: "date", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "RenewedAccessUntil", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "PreviousPeople", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "PreviousPlan", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "PreviousAccessUntil", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "RenewsCompanyId", schema: "tenancy", table: "SiteOrders");
        }
    }
}
