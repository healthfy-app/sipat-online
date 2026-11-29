using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The company's chat: text messages in a general group and one per unit, what was reported, who is muted, who
    /// confirmed the notice, how far each one read, the words the operation blocks and the profile pictures. A company
    /// starts with its chat off; a unit can be left out of it.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261216100000_AddChat")]
    public partial class AddChat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "chat");

            migrationBuilder.AddColumn<bool>(name: "ChatEnabled", schema: "tenancy", table: "Tenants",
                type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<bool>(name: "ChatDisabled", schema: "identity", table: "CompanyUnits",
                type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Messages",
                schema: "chat",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromOperation = table.Column<bool>(type: "boolean", nullable: false),
                    Body = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RemovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RemovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    RemovalReason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_Messages", item => item.Id));
            migrationBuilder.CreateIndex(name: "IX_Messages_TenantId_UnitId_Id", schema: "chat", table: "Messages",
                columns: new[] { "TenantId", "UnitId", "Id" });
            migrationBuilder.CreateIndex(name: "IX_Messages_SentAt", schema: "chat", table: "Messages", column: "SentAt");
            migrationBuilder.CreateIndex(name: "IX_Messages_AuthorId", schema: "chat", table: "Messages", column: "AuthorId");

            migrationBuilder.CreateTable(
                name: "Reports",
                schema: "chat",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    MessageId = table.Column<long>(type: "bigint", nullable: false),
                    ReporterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reports", item => item.Id);
                    table.ForeignKey(name: "FK_Reports_Messages_MessageId", column: item => item.MessageId,
                        principalSchema: "chat", principalTable: "Messages", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                });
            migrationBuilder.CreateIndex(name: "IX_Reports_MessageId_ReporterId", schema: "chat", table: "Reports",
                columns: new[] { "MessageId", "ReporterId" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_Reports_TenantId_ResolvedAt", schema: "chat", table: "Reports",
                columns: new[] { "TenantId", "ResolvedAt" });

            migrationBuilder.CreateTable(
                name: "Mutes",
                schema: "chat",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    MutedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    MutedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_Mutes", item => new { item.TenantId, item.UserId }));

            migrationBuilder.CreateTable(
                name: "Acceptances",
                schema: "chat",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_Acceptances", item => item.UserId));
            migrationBuilder.CreateIndex(name: "IX_Acceptances_TenantId", schema: "chat", table: "Acceptances", column: "TenantId");

            migrationBuilder.CreateTable(
                name: "Reads",
                schema: "chat",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastReadId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_Reads", item => new { item.UserId, item.TenantId, item.GroupId }));

            migrationBuilder.CreateTable(
                name: "BlockedWords",
                schema: "chat",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Word = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    WordKey = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_BlockedWords", item => item.Id));
            migrationBuilder.CreateIndex(name: "IX_BlockedWords_WordKey", schema: "chat", table: "BlockedWords",
                column: "WordKey", unique: true);

            migrationBuilder.CreateTable(
                name: "UserPictures",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Data = table.Column<byte[]>(type: "bytea", nullable: false),
                    Version = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_UserPictures", item => item.UserId));
            migrationBuilder.CreateIndex(name: "IX_UserPictures_TenantId", schema: "identity", table: "UserPictures", column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "UserPictures", schema: "identity");
            migrationBuilder.DropTable(name: "BlockedWords", schema: "chat");
            migrationBuilder.DropTable(name: "Reads", schema: "chat");
            migrationBuilder.DropTable(name: "Acceptances", schema: "chat");
            migrationBuilder.DropTable(name: "Mutes", schema: "chat");
            migrationBuilder.DropTable(name: "Reports", schema: "chat");
            migrationBuilder.DropTable(name: "Messages", schema: "chat");
            migrationBuilder.DropColumn(name: "ChatDisabled", schema: "identity", table: "CompanyUnits");
            migrationBuilder.DropColumn(name: "ChatEnabled", schema: "tenancy", table: "Tenants");
        }
    }
}
