using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The prize draw at the end of each training: the switch the operation turns on per company, the draws, their urns and their picks.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270122100000_AddPrizeDraws")]
    public partial class AddPrizeDraws : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "DrawEnabled", schema: "tenancy", table: "Tenants", type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PrizeDraws",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SipatEventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Mode = table.Column<int>(type: "integer", nullable: false),
                    Rule = table.Column<int>(type: "integer", nullable: false),
                    Chances = table.Column<int>(type: "integer", nullable: false),
                    Prizes = table.Column<int>(type: "integer", nullable: false),
                    UnitIds = table.Column<string>(type: "character varying(3700)", maxLength: 3700, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_PrizeDraws", item => item.Id));
            migrationBuilder.CreateIndex(name: "IX_PrizeDraws_TenantId_SipatEventId", schema: "learning", table: "PrizeDraws",
                columns: ["TenantId", "SipatEventId"]);

            migrationBuilder.CreateTable(
                name: "PrizeDrawEntries",
                schema: "learning",
                columns: table => new
                {
                    DrawId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    DaysDone = table.Column<int>(type: "integer", nullable: false),
                    Chances = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_PrizeDrawEntries", item => new { item.DrawId, item.ParticipantId }));
            migrationBuilder.CreateIndex(name: "IX_PrizeDrawEntries_TenantId", schema: "learning", table: "PrizeDrawEntries", column: "TenantId");

            migrationBuilder.CreateTable(
                name: "PrizeDrawPicks",
                schema: "learning",
                columns: table => new
                {
                    DrawId = table.Column<Guid>(type: "uuid", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Round = table.Column<int>(type: "integer", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_PrizeDrawPicks", item => new { item.DrawId, item.Order }));
            migrationBuilder.CreateIndex(name: "IX_PrizeDrawPicks_TenantId", schema: "learning", table: "PrizeDrawPicks", column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PrizeDrawPicks", schema: "learning");
            migrationBuilder.DropTable(name: "PrizeDrawEntries", schema: "learning");
            migrationBuilder.DropTable(name: "PrizeDraws", schema: "learning");
            migrationBuilder.DropColumn(name: "DrawEnabled", schema: "tenancy", table: "Tenants");
        }
    }
}
