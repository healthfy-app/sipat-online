using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The comment of a like: what the person writes in the small box after liking a video. It lives with the like, apart
    /// from the comments under the video.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261220100000_AddVideoLikeComment")]
    public partial class AddVideoLikeComment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "Comment", schema: "comments", table: "VideoLikes",
                type: "character varying(1000)", maxLength: 1000, nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "CommentedAt", schema: "comments", table: "VideoLikes",
                type: "timestamp with time zone", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CommentedAt", schema: "comments", table: "VideoLikes");
            migrationBuilder.DropColumn(name: "Comment", schema: "comments", table: "VideoLikes");
        }
    }
}
