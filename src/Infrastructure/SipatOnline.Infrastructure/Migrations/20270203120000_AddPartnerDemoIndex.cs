using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// A partner has one demonstration company. The rule was a check before the creation, so two clicks at the same time
    /// opened two; this index makes the database refuse the second, and the use case answers that the demonstration exists.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270203120000_AddPartnerDemoIndex")]
    public partial class AddPartnerDemoIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.CreateIndex(
                name: "IX_Tenants_PartnerDemo",
                schema: "tenancy",
                table: "Tenants",
                column: "PartnerId",
                unique: true,
                filter: "\"IsDemo\" AND \"PartnerId\" IS NOT NULL");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropIndex(name: "IX_Tenants_PartnerDemo", schema: "tenancy", table: "Tenants");
    }
}
