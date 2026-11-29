using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The level of a game: easy (0), medium (1) or hard (2). The games there are become medium, which plays as they did.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261223100000_AddGameDifficulty")]
    public partial class AddGameDifficulty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Difficulty",
                schema: "learning",
                table: "GameModules",
                type: "integer",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Difficulty", schema: "learning", table: "GameModules");
        }
    }
}
