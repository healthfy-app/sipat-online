using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The city of each company, as its IBGE code. A company has none until the operation says where it is.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270115100000_AddCompanyCity")]
    public partial class AddCompanyCity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "CityCode", schema: "tenancy", table: "Tenants", type: "integer", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CityCode", schema: "tenancy", table: "Tenants");
        }
    }
}
