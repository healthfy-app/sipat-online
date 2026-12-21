using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>Which company opened each upload it sends straight to the bucket, so no other one concludes or gives it up.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270203100000_AddCompanyVideoUploads")]
    public partial class AddCompanyVideoUploads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanyVideoUploads",
                schema: "tenancy",
                columns: table => new
                {
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_CompanyVideoUploads", x => x.VideoId));

            migrationBuilder.CreateIndex(
                name: "IX_CompanyVideoUploads_TenantId",
                schema: "tenancy",
                table: "CompanyVideoUploads",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "CompanyVideoUploads", schema: "tenancy");
        }
    }
}
