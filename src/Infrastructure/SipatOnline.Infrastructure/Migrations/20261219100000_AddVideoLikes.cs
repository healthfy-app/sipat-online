using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The likes of the videos of a training: one row per person and video, and no dislike.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261219100000_AddVideoLikes")]
    public partial class AddVideoLikes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VideoLikes",
                schema: "comments",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SipatEventId = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoReference = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LikedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoLikes", item => new { item.TenantId, item.SipatEventId, item.VideoReference, item.UserId });
                });
            migrationBuilder.CreateIndex(name: "IX_VideoLikes_TenantId_UserId", schema: "comments", table: "VideoLikes",
                columns: new[] { "TenantId", "UserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "VideoLikes", schema: "comments");
        }
    }
}
