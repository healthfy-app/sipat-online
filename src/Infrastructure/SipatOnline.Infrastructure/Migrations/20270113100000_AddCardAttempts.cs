using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>How many times a card typed on the site was sent to the gateway for an order: an order tries a few cards, not a list of them.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270113100000_AddCardAttempts")]
    public partial class AddCardAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "CardAttempts", schema: "tenancy", table: "SiteOrders", type: "integer", nullable: false, defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CardAttempts", schema: "tenancy", table: "SiteOrders");
        }
    }
}
