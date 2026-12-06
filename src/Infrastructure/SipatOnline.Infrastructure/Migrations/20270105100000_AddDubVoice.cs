using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The voice asked for each dub: a woman's or a man's.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270105100000_AddDubVoice")]
    public partial class AddDubVoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Voice",
                schema: "learning",
                table: "PlatformVideoDubs",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Voice", schema: "learning", table: "PlatformVideoDubs");
        }
    }
}
