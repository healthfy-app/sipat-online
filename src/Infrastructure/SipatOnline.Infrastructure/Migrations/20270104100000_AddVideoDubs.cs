using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The dubbed sound of each video, one per language: where it stands, the voice and how much was spoken.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270104100000_AddVideoDubs")]
    public partial class AddVideoDubs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlatformVideoDubs",
                schema: "learning",
                columns: table => new
                {
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    Speaker = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Characters = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformVideoDubs", item => new { item.VideoId, item.Language });
                    table.ForeignKey(
                        name: "FK_PlatformVideoDubs_PlatformCourseVideos_VideoId",
                        column: item => item.VideoId,
                        principalSchema: "learning",
                        principalTable: "PlatformCourseVideos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PlatformVideoDubs", schema: "learning");
        }
    }
}
