using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>Partners: a tenant is a company or a partner, a company may point to the partner that takes care of it, and both may keep their CNPJ.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270201100000_AddPartners")]
    public partial class AddPartners : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "Kind", schema: "tenancy", table: "Tenants", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<Guid>(name: "PartnerId", schema: "tenancy", table: "Tenants", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<string>(name: "Cnpj", schema: "tenancy", table: "Tenants", type: "character varying(14)", maxLength: 14, nullable: true);
            migrationBuilder.CreateIndex(name: "IX_Tenants_PartnerId", schema: "tenancy", table: "Tenants", column: "PartnerId");
            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_Tenants_PartnerId",
                schema: "tenancy",
                table: "Tenants",
                column: "PartnerId",
                principalSchema: "tenancy",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Tenants_Tenants_PartnerId", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropIndex(name: "IX_Tenants_PartnerId", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropColumn(name: "Kind", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropColumn(name: "PartnerId", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropColumn(name: "Cnpj", schema: "tenancy", table: "Tenants");
        }
    }
}
