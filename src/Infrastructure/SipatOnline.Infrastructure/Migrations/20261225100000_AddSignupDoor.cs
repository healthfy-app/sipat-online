using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The way in at the login page: who has no access and no key asks from there and waits for someone of the company. It is
    /// kept beside the links the company makes, one for each company; the links there are stay as they were.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261225100000_AddSignupDoor")]
    public partial class AddSignupDoor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AtLogin",
                schema: "signup",
                table: "SignupLinks",
                type: "boolean",
                nullable: false,
                defaultValue: false);
            migrationBuilder.AddColumn<bool>(
                name: "AskPlace",
                schema: "signup",
                table: "SignupLinks",
                type: "boolean",
                nullable: false,
                defaultValue: true);
            migrationBuilder.CreateIndex(name: "UX_SignupLinks_Door", schema: "signup", table: "SignupLinks", column: "TenantId",
                unique: true, filter: "\"AtLogin\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // the door is not a link anyone can open by a key: without its column it would be one nobody can use
            migrationBuilder.Sql("""DELETE FROM signup."SignupLinks" WHERE "AtLogin";""");
            migrationBuilder.DropIndex(name: "UX_SignupLinks_Door", schema: "signup", table: "SignupLinks");
            migrationBuilder.DropColumn(name: "AskPlace", schema: "signup", table: "SignupLinks");
            migrationBuilder.DropColumn(name: "AtLogin", schema: "signup", table: "SignupLinks");
        }
    }
}
