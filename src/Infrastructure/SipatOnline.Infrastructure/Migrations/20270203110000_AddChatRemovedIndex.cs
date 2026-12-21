using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// An open chat asks every few seconds which messages of the group were removed lately. Only the removed or hidden ones
    /// are in this index, so that question stops reading every message of the group.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270203110000_AddChatRemovedIndex")]
    public partial class AddChatRemovedIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.CreateIndex(
                name: "IX_Messages_Removed",
                schema: "chat",
                table: "Messages",
                columns: new[] { "TenantId", "UnitId" },
                filter: "\"RemovedAt\" IS NOT NULL OR \"HiddenAt\" IS NOT NULL");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropIndex(name: "IX_Messages_Removed", schema: "chat", table: "Messages");
    }
}
