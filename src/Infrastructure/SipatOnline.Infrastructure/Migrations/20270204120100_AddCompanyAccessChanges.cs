using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// Each change of a company's last open day, as data. Until now it was only a text in the audit ("old→new · where it came
    /// from"), and the operation's pages read the renewals out of that text. The changes already made are copied from it right
    /// after the migrations (AccessChangesFromAuditSeed).
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204120100_AddCompanyAccessChanges")]
    public partial class AddCompanyAccessChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanyAccessChanges",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    NewUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ActorId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Origin = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsReopening = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_CompanyAccessChanges", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_CompanyAccessChanges_TenantId_ChangedAt",
                schema: "tenancy",
                table: "CompanyAccessChanges",
                columns: new[] { "TenantId", "ChangedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "CompanyAccessChanges", schema: "tenancy");
        }
    }
}
