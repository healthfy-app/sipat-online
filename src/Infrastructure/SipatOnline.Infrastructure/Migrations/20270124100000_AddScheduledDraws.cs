using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// A draw set ahead on a day of the training, at an hour: its name, the day (its id) and the hour, waiting until the platform
    /// draws it; the status is looked up to find the ones whose hour came.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270124100000_AddScheduledDraws")]
    public partial class AddScheduledDraws : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "Name", schema: "learning", table: "PrizeDraws", type: "character varying(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "DayId", schema: "learning", table: "PrizeDraws", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<TimeOnly>(name: "Time", schema: "learning", table: "PrizeDraws", type: "time without time zone", nullable: true);
            migrationBuilder.CreateIndex(name: "IX_PrizeDraws_Status", schema: "learning", table: "PrizeDraws", column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_PrizeDraws_Status", schema: "learning", table: "PrizeDraws");
            migrationBuilder.DropColumn(name: "Name", schema: "learning", table: "PrizeDraws");
            migrationBuilder.DropColumn(name: "DayId", schema: "learning", table: "PrizeDraws");
            migrationBuilder.DropColumn(name: "Time", schema: "learning", table: "PrizeDraws");
        }
    }
}
