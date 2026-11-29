using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// What an investigation needs of the chat: a report says what it is about, a message can be hidden while it is
    /// looked at and preserved past its time, and every file the operation takes out is recorded with its hash.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261217100000_AddChatEvidence")]
    public partial class AddChatEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(name: "HiddenAt", schema: "chat", table: "Messages",
                type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "PreservedAt", schema: "chat", table: "Messages",
                type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<string>(name: "PreservedReason", schema: "chat", table: "Messages",
                type: "character varying(200)", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Category", schema: "chat", table: "Reports",
                type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "outro");

            migrationBuilder.CreateTable(
                name: "Exports",
                schema: "chat",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    AllGroups = table.Column<bool>(type: "boolean", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RequestedBy = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    MessageCount = table.Column<int>(type: "integer", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExportedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    ExportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_Exports", item => item.Id));
            migrationBuilder.CreateIndex(name: "IX_Exports_TenantId_ExportedAt", schema: "chat", table: "Exports",
                columns: new[] { "TenantId", "ExportedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Exports", schema: "chat");
            migrationBuilder.DropColumn(name: "Category", schema: "chat", table: "Reports");
            migrationBuilder.DropColumn(name: "PreservedReason", schema: "chat", table: "Messages");
            migrationBuilder.DropColumn(name: "PreservedAt", schema: "chat", table: "Messages");
            migrationBuilder.DropColumn(name: "HiddenAt", schema: "chat", table: "Messages");
        }
    }
}
