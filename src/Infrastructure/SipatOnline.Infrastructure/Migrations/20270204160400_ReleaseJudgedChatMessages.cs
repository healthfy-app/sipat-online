using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// A message reported as serious was kept as evidence for good even after the moderation looked at it and left it where
    /// it was. The decision now releases it; this releases the ones decided before. What still waits for a decision, what was
    /// taken away and what an export covers (it may have asked to keep it for a case) stay kept.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204160400_ReleaseJudgedChatMessages")]
    public partial class ReleaseJudgedChatMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("""
                UPDATE chat."Messages" AS message SET "PreservedAt" = NULL, "PreservedReason" = NULL
                WHERE message."PreservedReason" = 'Denúncia grave em análise' AND message."HiddenAt" IS NULL AND message."RemovedAt" IS NULL
                  AND NOT EXISTS (SELECT 1 FROM chat."Reports" AS report WHERE report."MessageId" = message."Id" AND report."ResolvedAt" IS NULL)
                  AND NOT EXISTS (SELECT 1 FROM chat."Exports" AS export WHERE export."TenantId" = message."TenantId"
                      AND (message."SentAt" AT TIME ZONE 'America/Sao_Paulo')::date BETWEEN export."FromDate" AND export."ToDate");
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // nothing says which messages were kept: only their data changed, and the version before works with them released
        }
    }
}
