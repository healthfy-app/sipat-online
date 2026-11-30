using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The help: what the people of a company ask its administration, what the administration asks the operation, and the
    /// frequent questions that come out of it. Every company starts with it on: nothing there was changes.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261226100000_AddHelp")]
    public partial class AddHelp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "help");

            migrationBuilder.AddColumn<bool>(name: "HelpDisabled", schema: "tenancy", table: "Tenants",
                type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.CreateTable(
                name: "HelpArticles",
                schema: "help",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Question = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Answer = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Subject = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Audience = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Published = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_HelpArticles", item => item.Id));

            migrationBuilder.CreateTable(
                name: "HelpRequests",
                schema: "help",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToOperation = table.Column<bool>(type: "boolean", nullable: false),
                    OriginId = table.Column<long>(type: "bigint", nullable: true),
                    Subject = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Excerpt = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastMessageAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    WaitingSince = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FirstAnsweredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastAnswerId = table.Column<long>(type: "bigint", nullable: false),
                    RequesterReadId = table.Column<long>(type: "bigint", nullable: false),
                    Page = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Device = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ArticleId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HelpRequests", item => item.Id);
                    table.ForeignKey(name: "FK_HelpRequests_HelpRequests_OriginId", column: item => item.OriginId,
                        principalSchema: "help", principalTable: "HelpRequests", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(name: "FK_HelpRequests_HelpArticles_ArticleId", column: item => item.ArticleId,
                        principalSchema: "help", principalTable: "HelpArticles", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                });
            migrationBuilder.CreateIndex(name: "IX_HelpRequests_RequesterId_ToOperation", schema: "help", table: "HelpRequests",
                columns: new[] { "RequesterId", "ToOperation" });
            migrationBuilder.CreateIndex(name: "IX_HelpRequests_TenantId_ToOperation_Status", schema: "help", table: "HelpRequests",
                columns: new[] { "TenantId", "ToOperation", "Status" });
            migrationBuilder.CreateIndex(name: "IX_HelpRequests_ToOperation_Status_WaitingSince", schema: "help", table: "HelpRequests",
                columns: new[] { "ToOperation", "Status", "WaitingSince" });
            migrationBuilder.CreateIndex(name: "IX_HelpRequests_LastMessageAt", schema: "help", table: "HelpRequests", column: "LastMessageAt");
            migrationBuilder.CreateIndex(name: "IX_HelpRequests_OriginId", schema: "help", table: "HelpRequests", column: "OriginId");
            migrationBuilder.CreateIndex(name: "IX_HelpRequests_ArticleId", schema: "help", table: "HelpRequests", column: "ArticleId");

            migrationBuilder.CreateTable(
                name: "HelpMessages",
                schema: "help",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RequestId = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Side = table.Column<int>(type: "integer", nullable: false),
                    Body = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HelpMessages", item => item.Id);
                    table.ForeignKey(name: "FK_HelpMessages_HelpRequests_RequestId", column: item => item.RequestId,
                        principalSchema: "help", principalTable: "HelpRequests", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                });
            migrationBuilder.CreateIndex(name: "IX_HelpMessages_RequestId_Id", schema: "help", table: "HelpMessages", columns: new[] { "RequestId", "Id" });
            migrationBuilder.CreateIndex(name: "IX_HelpMessages_AuthorId", schema: "help", table: "HelpMessages", column: "AuthorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "HelpMessages", schema: "help");
            migrationBuilder.DropTable(name: "HelpRequests", schema: "help");
            migrationBuilder.DropTable(name: "HelpArticles", schema: "help");
            migrationBuilder.DropColumn(name: "HelpDisabled", schema: "tenancy", table: "Tenants");
        }
    }
}
