using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The likes of the comments under the videos (and of their answers): one row per person and comment.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261221100000_AddCommentLikes")]
    public partial class AddCommentLikes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommentLikes",
                schema: "comments",
                columns: table => new
                {
                    CommentId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    LikedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommentLikes", item => new { item.CommentId, item.UserId });
                    table.ForeignKey(name: "FK_CommentLikes_Comments_CommentId", column: item => item.CommentId,
                        principalSchema: "comments", principalTable: "Comments", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                });
            migrationBuilder.CreateIndex(name: "IX_CommentLikes_TenantId_LikedAt", schema: "comments", table: "CommentLikes",
                columns: new[] { "TenantId", "LikedAt" });
            migrationBuilder.CreateIndex(name: "IX_CommentLikes_UserId", schema: "comments", table: "CommentLikes", column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "CommentLikes", schema: "comments");
        }
    }
}
