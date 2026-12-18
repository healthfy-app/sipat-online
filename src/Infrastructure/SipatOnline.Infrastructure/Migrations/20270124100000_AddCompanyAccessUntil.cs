using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The last day each company is open. Null is no term, as every company has been until now.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270124100000_AddCompanyAccessUntil")]
    public partial class AddCompanyAccessUntil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(name: "AccessUntil", schema: "tenancy", table: "Tenants", type: "date", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AccessUntil", schema: "tenancy", table: "Tenants");
        }
    }
}
