using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// Indexes for filters the code already has (INF-10): progress and lessons of a content (TrackId), the lessons that play
    /// a video of the library (ProviderAssetReference), the certificates of a training (SipatEventId) and the certificates the
    /// archive has not saved yet (only those rows, so each round of the archive finds them without reading the others).
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270203120000_AddMissingFilterIndexes")]
    public partial class AddMissingFilterIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_LearningProgress_TrackId",
                schema: "learning",
                table: "LearningProgress",
                column: "TrackId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningLessons_ProviderAssetReference",
                schema: "learning",
                table: "LearningLessons",
                column: "ProviderAssetReference");

            migrationBuilder.CreateIndex(
                name: "IX_LearningLessons_TrackId",
                schema: "learning",
                table: "LearningLessons",
                column: "TrackId");

            migrationBuilder.CreateIndex(
                name: "IX_ParticipationCertificates_SipatEventId",
                schema: "learning",
                table: "ParticipationCertificates",
                column: "SipatEventId");

            migrationBuilder.CreateIndex(
                name: "IX_ParticipationCertificates_Unarchived",
                schema: "learning",
                table: "ParticipationCertificates",
                column: "Id",
                filter: "\"ArchiveKey\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_ParticipationCertificates_Unarchived", schema: "learning", table: "ParticipationCertificates");
            migrationBuilder.DropIndex(name: "IX_ParticipationCertificates_SipatEventId", schema: "learning", table: "ParticipationCertificates");
            migrationBuilder.DropIndex(name: "IX_LearningLessons_TrackId", schema: "learning", table: "LearningLessons");
            migrationBuilder.DropIndex(name: "IX_LearningLessons_ProviderAssetReference", schema: "learning", table: "LearningLessons");
            migrationBuilder.DropIndex(name: "IX_LearningProgress_TrackId", schema: "learning", table: "LearningProgress");
        }
    }
}
