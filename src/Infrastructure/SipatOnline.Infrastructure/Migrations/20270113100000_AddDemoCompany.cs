using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>Which companies are demonstrations. Every company starts as a client.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270113100000_AddDemoCompany")]
    public partial class AddDemoCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "IsDemo", schema: "tenancy", table: "Tenants", type: "boolean", nullable: false, defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "IsDemo", schema: "tenancy", table: "Tenants");
        }
    }
}
