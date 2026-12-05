using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The operation turns the 3D character off for a company. Every company, the ones there are too, starts with it on.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270101100000_AddAvatar3d")]
    public partial class AddAvatar3d : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "Avatar3dDisabled", schema: "tenancy", table: "Tenants",
                type: "boolean", nullable: false, defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Avatar3dDisabled", schema: "tenancy", table: "Tenants");
        }
    }
}
