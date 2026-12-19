using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>An order made from a partner's panel keeps the partner: the company it opens is that partner's.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270202110000_AddSiteOrderPartner")]
    public partial class AddSiteOrderPartner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AddColumn<Guid>(name: "PartnerId", schema: "tenancy", table: "SiteOrders", type: "uuid", nullable: true);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropColumn(name: "PartnerId", schema: "tenancy", table: "SiteOrders");
    }
}
