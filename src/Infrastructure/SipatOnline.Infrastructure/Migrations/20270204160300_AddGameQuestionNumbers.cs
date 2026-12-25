using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The number the next question written in a game gets. The questions there are today have the number of their place, which
    /// is below every number given, so nothing already answered changes.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204160300_AddGameQuestionNumbers")]
    public partial class AddGameQuestionNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "NextQuestionNumber",
                schema: "learning",
                table: "GameModules",
                type: "integer",
                nullable: false,
                defaultValue: 50);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "NextQuestionNumber", schema: "learning", table: "GameModules");
        }
    }
}
