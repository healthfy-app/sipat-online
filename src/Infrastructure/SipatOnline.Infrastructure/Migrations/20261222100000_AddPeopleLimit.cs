using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>How many participants a company may have, as it was sold. The companies there are keep having no limit.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261222100000_AddPeopleLimit")]
    public partial class AddPeopleLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxPeople",
                schema: "tenancy",
                table: "Tenants",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "MaxPeople", schema: "tenancy", table: "Tenants");
        }
    }
}
