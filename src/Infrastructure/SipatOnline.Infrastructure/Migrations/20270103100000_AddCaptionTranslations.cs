using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>Subtitles in other languages: what made each one, and whether a person corrected it.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270103100000_AddCaptionTranslations")]
    public partial class AddCaptionTranslations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Engine",
                schema: "learning",
                table: "PlatformVideoCaptions",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Revised",
                schema: "learning",
                table: "PlatformVideoCaptions",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Revised", schema: "learning", table: "PlatformVideoCaptions");
            migrationBuilder.DropColumn(name: "Engine", schema: "learning", table: "PlatformVideoCaptions");
        }
    }
}
