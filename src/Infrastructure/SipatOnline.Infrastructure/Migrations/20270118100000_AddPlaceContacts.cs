using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>How to reach each place of the operation's map and its street address: a company's, a unit's and a company of the market's.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270118100000_AddPlaceContacts")]
    public partial class AddPlaceContacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "Address", schema: "tenancy", table: "Tenants", type: "character varying(300)", maxLength: 300, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Contact", schema: "tenancy", table: "Tenants", type: "character varying(200)", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Address", schema: "identity", table: "CompanyUnits", type: "character varying(300)", maxLength: 300, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Contact", schema: "identity", table: "CompanyUnits", type: "character varying(200)", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Address", schema: "tenancy", table: "MarketCompanies", type: "character varying(300)", maxLength: 300, nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Address", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropColumn(name: "Contact", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropColumn(name: "Address", schema: "identity", table: "CompanyUnits");
            migrationBuilder.DropColumn(name: "Contact", schema: "identity", table: "CompanyUnits");
            migrationBuilder.DropColumn(name: "Address", schema: "tenancy", table: "MarketCompanies");
        }
    }
}
