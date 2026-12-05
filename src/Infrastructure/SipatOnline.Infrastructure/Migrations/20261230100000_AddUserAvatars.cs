using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The character each person chose for themselves, which shows beside their name in the games ranking.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261230100000_AddUserAvatars")]
    public partial class AddUserAvatars : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserAvatars",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Look = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_UserAvatars", item => item.UserId));
            migrationBuilder.CreateIndex(name: "IX_UserAvatars_TenantId", schema: "identity", table: "UserAvatars", column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "UserAvatars", schema: "identity");
        }
    }
}
