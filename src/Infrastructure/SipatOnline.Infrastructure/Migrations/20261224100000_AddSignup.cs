using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The signup by a company's link: the links, who signed up and waits to be let in, and the HR list of who may come in
    /// at once. No company has a link until it makes one.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261224100000_AddSignup")]
    public partial class AddSignup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "signup");

            migrationBuilder.CreateTable(
                name: "SignupLinks",
                schema: "signup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    KeyHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    KeySealed = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    KeyChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    SectorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Gate = table.Column<int>(type: "integer", nullable: false),
                    Instant = table.Column<bool>(type: "boolean", nullable: false),
                    MaxPeople = table.Column<int>(type: "integer", nullable: false),
                    UsedCount = table.Column<int>(type: "integer", nullable: false),
                    Misses = table.Column<int>(type: "integer", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsOpen = table.Column<bool>(type: "boolean", nullable: false),
                    Registration = table.Column<int>(type: "integer", nullable: false),
                    Email = table.Column<int>(type: "integer", nullable: false),
                    Phone = table.Column<int>(type: "integer", nullable: false),
                    Picture = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignupLinks", item => item.Id);
                    table.ForeignKey(name: "FK_SignupLinks_CompanyUnits_UnitId", column: item => item.UnitId,
                        principalSchema: "identity", principalTable: "CompanyUnits", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(name: "FK_SignupLinks_CompanySectors_SectorId", column: item => item.SectorId,
                        principalSchema: "identity", principalTable: "CompanySectors", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                });
            migrationBuilder.CreateIndex(name: "IX_SignupLinks_KeyHash", schema: "signup", table: "SignupLinks", column: "KeyHash", unique: true);
            migrationBuilder.CreateIndex(name: "IX_SignupLinks_TenantId", schema: "signup", table: "SignupLinks", column: "TenantId");
            migrationBuilder.CreateIndex(name: "IX_SignupLinks_UnitId", schema: "signup", table: "SignupLinks", column: "UnitId");
            migrationBuilder.CreateIndex(name: "IX_SignupLinks_SectorId", schema: "signup", table: "SignupLinks", column: "SectorId");

            migrationBuilder.CreateTable(
                name: "SignupRequests",
                schema: "signup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkId = table.Column<Guid>(type: "uuid", nullable: true),
                    LinkName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    NameKey = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    RegistrationNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    SectorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Login = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    NormalizedLogin = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    LoginGenerated = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    Picture = table.Column<byte[]>(type: "bytea", nullable: true),
                    PictureVersion = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ReceiptHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecidedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignupRequests", item => item.Id);
                    table.ForeignKey(name: "FK_SignupRequests_SignupLinks_LinkId", column: item => item.LinkId,
                        principalSchema: "signup", principalTable: "SignupLinks", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(name: "FK_SignupRequests_CompanyUnits_UnitId", column: item => item.UnitId,
                        principalSchema: "identity", principalTable: "CompanyUnits", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(name: "FK_SignupRequests_CompanySectors_SectorId", column: item => item.SectorId,
                        principalSchema: "identity", principalTable: "CompanySectors", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                });
            migrationBuilder.CreateIndex(name: "UX_SignupRequests_Receipt", schema: "signup", table: "SignupRequests", column: "ReceiptHash", unique: true);
            migrationBuilder.CreateIndex(name: "UX_SignupRequests_Waiting_Login", schema: "signup", table: "SignupRequests",
                columns: new[] { "TenantId", "NormalizedLogin" }, unique: true, filter: "\"Status\" = 0");
            migrationBuilder.CreateIndex(name: "IX_SignupRequests_TenantId_Status_CreatedAt", schema: "signup", table: "SignupRequests",
                columns: new[] { "TenantId", "Status", "CreatedAt" });
            migrationBuilder.CreateIndex(name: "IX_SignupRequests_LinkId", schema: "signup", table: "SignupRequests", column: "LinkId");
            migrationBuilder.CreateIndex(name: "IX_SignupRequests_UnitId", schema: "signup", table: "SignupRequests", column: "UnitId");
            migrationBuilder.CreateIndex(name: "IX_SignupRequests_SectorId", schema: "signup", table: "SignupRequests", column: "SectorId");

            migrationBuilder.CreateTable(
                name: "SignupRoster",
                schema: "signup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    SectorId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClaimedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignupRoster", item => item.Id);
                    table.ForeignKey(name: "FK_SignupRoster_CompanyUnits_UnitId", column: item => item.UnitId,
                        principalSchema: "identity", principalTable: "CompanyUnits", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(name: "FK_SignupRoster_CompanySectors_SectorId", column: item => item.SectorId,
                        principalSchema: "identity", principalTable: "CompanySectors", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
                });
            migrationBuilder.CreateIndex(name: "IX_SignupRoster_TenantId_RegistrationNumber", schema: "signup", table: "SignupRoster",
                columns: new[] { "TenantId", "RegistrationNumber" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_SignupRoster_UnitId", schema: "signup", table: "SignupRoster", column: "UnitId");
            migrationBuilder.CreateIndex(name: "IX_SignupRoster_SectorId", schema: "signup", table: "SignupRoster", column: "SectorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "SignupRequests", schema: "signup");
            migrationBuilder.DropTable(name: "SignupRoster", schema: "signup");
            migrationBuilder.DropTable(name: "SignupLinks", schema: "signup");
        }
    }
}
