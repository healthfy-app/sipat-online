using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>What an audit record says changed, for the actions that have something to say. Null for every record until now.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270124103000_AddAuditDetail")]
    public partial class AddAuditDetail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "Detail", schema: "audit", table: "AuditEntries", type: "character varying(500)", maxLength: 500, nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Detail", schema: "audit", table: "AuditEntries");
        }
    }
}
