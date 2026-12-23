using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// Each change of a company's last open day, as data. Until now it was only a text in the audit ("old→new · where it came
    /// from"), and the operation's pages read the renewals out of that text. The changes already made are copied from it, with
    /// the id of their audit line; a line that is not one of those texts is left behind, and the audit keeps them all.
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

            migrationBuilder.Sql(CopyOfTheAudit);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "CompanyAccessChanges", schema: "tenancy");
        }

        // the mark of a reopening is taken off the end first, and what is left is cut in the two days and the note; a day that
        // no calendar has leaves the line behind instead of stopping the migration
        private const string CopyOfTheAudit = """
            with marked as (
                select "Id", "TenantId", "ActorId", "OccurredAt",
                       "Detail" like '% · reabertura' as reopening,
                       regexp_replace("Detail", ' · reabertura$', '') as told
                from audit."AuditEntries"
                where "Action" = 'tenant.access_until' and "TenantId" is not null and "Detail" is not null
            ),
            cut as (
                select "Id", "TenantId", "ActorId", "OccurredAt", reopening,
                       regexp_match(told, '^(sem prazo|[0-9]{4}-[0-9]{2}-[0-9]{2})→(sem prazo|[0-9]{4}-[0-9]{2}-[0-9]{2})(?: · (.+))?$') as parts
                from marked
            ),
            lines as (
                select "Id", "TenantId", "ActorId", "OccurredAt", reopening,
                       nullif(parts[1], 'sem prazo') as had, nullif(parts[2], 'sem prazo') as got, parts[3] as note
                from cut
                where parts is not null
            )
            insert into tenancy."CompanyAccessChanges"
                ("Id", "TenantId", "PreviousUntil", "NewUntil", "ChangedAt", "ActorId", "Origin", "Reason", "IsReopening")
            select lines."Id", lines."TenantId", lines.had::date, lines.got::date, lines."OccurredAt", lines."ActorId",
                   coalesce(origins.number, 0),
                   case when origins.number is null then left(lines.note, 200) end,
                   lines.reopening
            from lines
            join tenancy."Tenants" as companies on companies."Id" = lines."TenantId"
            left join (values
                ('compra', 1),
                ('renovação', 2),
                ('renovação desfeita', 3),
                ('renovação desfeita (só os dias desta renovação)', 4)) as origins (words, number)
                on origins.words = lines.note and not lines.reopening
            where (lines.had is null or pg_input_is_valid(lines.had, 'date'))
              and (lines.got is null or pg_input_is_valid(lines.got, 'date'));
            """;
    }
}
