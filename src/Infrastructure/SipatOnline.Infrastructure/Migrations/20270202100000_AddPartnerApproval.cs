using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>A partner that applied on the site waits, turned off, until the operation approves it.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270202100000_AddPartnerApproval")]
    public partial class AddPartnerApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AddColumn<bool>(name: "AwaitingApproval", schema: "tenancy", table: "Tenants", type: "boolean", nullable: false, defaultValue: false);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropColumn(name: "AwaitingApproval", schema: "tenancy", table: "Tenants");
    }
}
