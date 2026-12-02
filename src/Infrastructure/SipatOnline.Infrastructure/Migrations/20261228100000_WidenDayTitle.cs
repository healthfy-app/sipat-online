using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The slogan of a day takes up to 160 letters on the board; the delivered day kept 120, and a longer one could not be published.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261228100000_WidenDayTitle")]
    public partial class WidenDayTitle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AlterColumn<string>(name: "DayTitle", schema: "learning", table: "LearningTracks",
                type: "character varying(160)", maxLength: 160, nullable: true,
                oldClrType: typeof(string), oldType: "character varying(120)", oldMaxLength: 120, oldNullable: true);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("""ALTER TABLE learning."LearningTracks" ALTER COLUMN "DayTitle" TYPE character varying(120) USING left("DayTitle", 120);""");
    }
}
