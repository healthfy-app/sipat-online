using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The e-mails of the site get a queue of their own, one row per e-mail, in place of the single marker on the order:
    /// the buyer's e-mail and the operation's no longer share a retry, and a quote's e-mail survives a restart.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270110100000_AddSiteMails")]
    public partial class AddSiteMails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiteMails",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Reference = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteMails", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SiteMails_DueAt",
                schema: "tenancy",
                table: "SiteMails",
                column: "DueAt");

            migrationBuilder.CreateIndex(
                name: "IX_SiteMails_Kind_Reference",
                schema: "tenancy",
                table: "SiteMails",
                columns: new[] { "Kind", "Reference" },
                unique: true);

            // The orders whose e-mails were still waiting go on waiting, now as two e-mails each: the buyer's (0) and the
            // operation's (1). Their age is the payment's, so one that waited for days is dropped instead of sent late.
            migrationBuilder.Sql(
                """
                INSERT INTO tenancy."SiteMails" ("Id", "Kind", "Reference", "CreatedAt", "DueAt", "Attempts")
                SELECT gen_random_uuid(), kind.value, orders."Id", COALESCE(orders."PaidAt", now()), now(), 0
                FROM tenancy."SiteOrders" AS orders
                CROSS JOIN (VALUES (0), (1)) AS kind(value)
                WHERE orders."MailDueAt" IS NOT NULL;
                """);

            migrationBuilder.DropIndex(name: "IX_SiteOrders_MailDueAt", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "MailDueAt", schema: "tenancy", table: "SiteOrders");
            migrationBuilder.DropColumn(name: "MailAttempts", schema: "tenancy", table: "SiteOrders");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(name: "MailDueAt", schema: "tenancy", table: "SiteOrders", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<int>(name: "MailAttempts", schema: "tenancy", table: "SiteOrders", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.CreateIndex(name: "IX_SiteOrders_MailDueAt", schema: "tenancy", table: "SiteOrders", column: "MailDueAt");
            migrationBuilder.DropTable(name: "SiteMails", schema: "tenancy");
        }
    }
}
