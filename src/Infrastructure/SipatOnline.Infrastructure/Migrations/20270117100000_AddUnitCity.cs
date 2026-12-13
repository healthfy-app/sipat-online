using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The city of each unit, as its IBGE code. A unit has none until the operation says where it is.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270117100000_AddUnitCity")]
    public partial class AddUnitCity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "CityCode", schema: "identity", table: "CompanyUnits", type: "integer", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CityCode", schema: "identity", table: "CompanyUnits");
        }
    }
}
