using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The quality report of a playback says which way the video's file came: straight from the storage or through
    /// the API (a network that does not reach the storage), and why the API was needed. Both are empty for the
    /// reports from before this was measured.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261215100000_AddPlaybackDelivery")]
    public partial class AddPlaybackDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "Delivery", schema: "learning", table: "PlaybackQualitySessions",
                type: "character varying(16)", maxLength: 16, nullable: true);
            migrationBuilder.AddColumn<string>(name: "FallbackReason", schema: "learning", table: "PlaybackQualitySessions",
                type: "character varying(16)", maxLength: 16, nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "FallbackReason", schema: "learning", table: "PlaybackQualitySessions");
            migrationBuilder.DropColumn(name: "Delivery", schema: "learning", table: "PlaybackQualitySessions");
        }
    }
}
