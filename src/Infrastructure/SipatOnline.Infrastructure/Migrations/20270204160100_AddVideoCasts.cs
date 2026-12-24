using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The people who speak in a video, heard once, and the voice each one is dubbed in. A dub may now have several voices, and
    /// their names need more room.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204160100_AddVideoCasts")]
    public partial class AddVideoCasts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlatformVideoCasts",
                schema: "learning",
                columns: table => new
                {
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeopleJson = table.Column<string>(type: "text", nullable: false),
                    TurnsJson = table.Column<string>(type: "text", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformVideoCasts", item => item.VideoId);
                    table.ForeignKey(
                        name: "FK_PlatformVideoCasts_PlatformCourseVideos_VideoId",
                        column: item => item.VideoId,
                        principalSchema: "learning",
                        principalTable: "PlatformCourseVideos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AlterColumn<string>(
                name: "Speaker",
                schema: "learning",
                table: "PlatformVideoDubs",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""UPDATE learning."PlatformVideoDubs" SET "Speaker" = left("Speaker", 40);""");
            migrationBuilder.AlterColumn<string>(
                name: "Speaker",
                schema: "learning",
                table: "PlatformVideoDubs",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.DropTable(name: "PlatformVideoCasts", schema: "learning");
        }
    }
}
