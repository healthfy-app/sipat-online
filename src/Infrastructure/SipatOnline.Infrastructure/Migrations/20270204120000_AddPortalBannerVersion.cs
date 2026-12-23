using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The address of a company's entry banner carried the size of the picture as its version, so a new banner of the same
    /// size kept the old one in the browsers. The database now keeps the start of the picture's hash, worked out by itself:
    /// the banners already there get theirs, and one changed by an older version of the portal gets a new one too.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204120000_AddPortalBannerVersion")]
    public partial class AddPortalBannerVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AddColumn<string>(
                name: "PortalBannerVersion",
                schema: "tenancy",
                table: "Tenants",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                computedColumnSql: "left(encode(sha256(\"PortalBannerData\"), 'hex'), 16)",
                stored: true);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropColumn(name: "PortalBannerVersion", schema: "tenancy", table: "Tenants");
    }
}
