using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>"Passar na frente": when the operation put a subtitle, a translation or a dub at the front of the queue.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270106100000_AddQueueFront")]
    public partial class AddQueueFront : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PrioritizedAt",
                schema: "learning",
                table: "PlatformVideoCaptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PrioritizedAt",
                schema: "learning",
                table: "PlatformVideoDubs",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "PrioritizedAt", schema: "learning", table: "PlatformVideoCaptions");
            migrationBuilder.DropColumn(name: "PrioritizedAt", schema: "learning", table: "PlatformVideoDubs");
        }
    }
}
