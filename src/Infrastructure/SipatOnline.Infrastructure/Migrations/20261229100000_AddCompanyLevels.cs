using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The levels of a company: who coordinates each unit, and who made each game. The two profiles that left go to the
    /// ones that stay: a company's main administrator is an administrator, and a supervisor is a collaborator. Nobody
    /// gains or loses a training: no audience, delivery, progress or certificate is touched.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261229100000_AddCompanyLevels")]
    public partial class AddCompanyLevels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UnitCoordinators",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitCoordinators", item => new { item.UserId, item.UnitId });
                    table.ForeignKey("FK_UnitCoordinators_CompanyUnits_UnitId", item => item.UnitId, principalSchema: "identity", principalTable: "CompanyUnits",
                        principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_UnitCoordinators_Users_UserId", item => item.UserId, principalSchema: "identity", principalTable: "Users",
                        principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                });
            migrationBuilder.CreateIndex(name: "IX_UnitCoordinators_TenantId", schema: "identity", table: "UnitCoordinators", column: "TenantId");
            migrationBuilder.CreateIndex(name: "IX_UnitCoordinators_UnitId", schema: "identity", table: "UnitCoordinators", column: "UnitId");

            migrationBuilder.AddColumn<Guid>(name: "CreatedBy", schema: "learning", table: "GameModules", type: "uuid", nullable: true);

            // an account keeps every other profile it has; the sessions open get the new one when they are next checked
            Move(migrationBuilder, "SUPERADMIN", "CLIENTADMIN");
            Move(migrationBuilder, "SUPERADMIN", "PARTICIPANT");
            Move(migrationBuilder, "SUPERVISOR", "PARTICIPANT");
            migrationBuilder.Sql("""DELETE FROM identity."AspNetRoles" WHERE "NormalizedName" IN ('SUPERADMIN', 'SUPERVISOR');""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "UnitCoordinators", schema: "identity");
            migrationBuilder.DropColumn(name: "CreatedBy", schema: "learning", table: "GameModules");
        }

        private static void Move(MigrationBuilder migrationBuilder, string from, string to) =>
            migrationBuilder.Sql($"""
                INSERT INTO identity."AspNetUserRoles" ("UserId", "RoleId")
                SELECT link."UserId", target."Id"
                FROM identity."AspNetUserRoles" link
                JOIN identity."AspNetRoles" source ON source."Id" = link."RoleId" AND source."NormalizedName" = '{from}'
                JOIN identity."AspNetRoles" target ON target."NormalizedName" = '{to}'
                ON CONFLICT DO NOTHING;
                """);
    }
}
