using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// What makes a draw checkable: the name of each prize, the fingerprint of the urn when it started, the photo of each prize, and of each pick
    /// the ticket drawn among the round's tickets and who did it.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270123100000_AddPrizeDrawRecord")]
    public partial class AddPrizeDrawRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "PrizeNames", schema: "learning", table: "PrizeDraws", type: "character varying(1000)",
                maxLength: 1000, nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "UrnCode", schema: "learning", table: "PrizeDraws", type: "character varying(19)",
                maxLength: 19, nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "By", schema: "learning", table: "PrizeDrawPicks", type: "character varying(64)",
                maxLength: 64, nullable: true);
            migrationBuilder.AddColumn<int>(name: "Ticket", schema: "learning", table: "PrizeDrawPicks", type: "integer", nullable: true);
            migrationBuilder.AddColumn<int>(name: "Tickets", schema: "learning", table: "PrizeDrawPicks", type: "integer", nullable: true);

            migrationBuilder.CreateTable(
                name: "PrizeDrawPhotos",
                schema: "learning",
                columns: table => new
                {
                    DrawId = table.Column<Guid>(type: "uuid", nullable: false),
                    Prize = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Data = table.Column<byte[]>(type: "bytea", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_PrizeDrawPhotos", item => new { item.DrawId, item.Prize }));
            migrationBuilder.CreateIndex(name: "IX_PrizeDrawPhotos_TenantId", schema: "learning", table: "PrizeDrawPhotos", column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PrizeDrawPhotos", schema: "learning");
            migrationBuilder.DropColumn(name: "PrizeNames", schema: "learning", table: "PrizeDraws");
            migrationBuilder.DropColumn(name: "UrnCode", schema: "learning", table: "PrizeDraws");
            migrationBuilder.DropColumn(name: "By", schema: "learning", table: "PrizeDrawPicks");
            migrationBuilder.DropColumn(name: "Ticket", schema: "learning", table: "PrizeDrawPicks");
            migrationBuilder.DropColumn(name: "Tickets", schema: "learning", table: "PrizeDrawPicks");
        }
    }
}
