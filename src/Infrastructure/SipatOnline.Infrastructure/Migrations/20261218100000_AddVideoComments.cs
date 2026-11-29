using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The comments under the videos of a training, their answers and what was reported about them. A company starts
    /// with its comments on.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261218100000_AddVideoComments")]
    public partial class AddVideoComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "comments");

            migrationBuilder.AddColumn<bool>(name: "CommentsDisabled", schema: "tenancy", table: "Tenants",
                type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Comments",
                schema: "comments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SipatEventId = table.Column<Guid>(type: "uuid", nullable: false),
                    VideoReference = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    VideoTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ParentId = table.Column<long>(type: "bigint", nullable: true),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromOperation = table.Column<bool>(type: "boolean", nullable: false),
                    FromCompany = table.Column<bool>(type: "boolean", nullable: false),
                    Body = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RemovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RemovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    HiddenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PreservedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comments", item => item.Id);
                    table.ForeignKey(name: "FK_Comments_Comments_ParentId", column: item => item.ParentId,
                        principalSchema: "comments", principalTable: "Comments", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                });
            migrationBuilder.CreateIndex(name: "IX_Comments_TenantId_SipatEventId_VideoReference_Id", schema: "comments", table: "Comments",
                columns: new[] { "TenantId", "SipatEventId", "VideoReference", "Id" }, filter: "\"ParentId\" IS NULL");
            migrationBuilder.CreateIndex(name: "IX_Comments_ParentId", schema: "comments", table: "Comments", column: "ParentId",
                filter: "\"ParentId\" IS NOT NULL");
            migrationBuilder.CreateIndex(name: "IX_Comments_TenantId_Id", schema: "comments", table: "Comments",
                columns: new[] { "TenantId", "Id" });
            migrationBuilder.CreateIndex(name: "IX_Comments_AuthorId", schema: "comments", table: "Comments", column: "AuthorId");
            migrationBuilder.CreateIndex(name: "IX_Comments_SentAt", schema: "comments", table: "Comments", column: "SentAt");

            migrationBuilder.CreateTable(
                name: "CommentReports",
                schema: "comments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommentId = table.Column<long>(type: "bigint", nullable: false),
                    ReporterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommentReports", item => item.Id);
                    table.ForeignKey(name: "FK_CommentReports_Comments_CommentId", column: item => item.CommentId,
                        principalSchema: "comments", principalTable: "Comments", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                });
            migrationBuilder.CreateIndex(name: "IX_CommentReports_CommentId_ReporterId", schema: "comments", table: "CommentReports",
                columns: new[] { "CommentId", "ReporterId" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_CommentReports_TenantId_ResolvedAt", schema: "comments", table: "CommentReports",
                columns: new[] { "TenantId", "ResolvedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "CommentReports", schema: "comments");
            migrationBuilder.DropTable(name: "Comments", schema: "comments");
            migrationBuilder.DropColumn(name: "CommentsDisabled", schema: "tenancy", table: "Tenants");
        }
    }
}
