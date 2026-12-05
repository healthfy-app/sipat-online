using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The name of a character says its hair when the person chose one, and the heads made after the library have longer names: 48 letters no longer hold it.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270102100000_WidenAvatarLook")]
    public partial class WidenAvatarLook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.AlterColumn<string>(name: "Look", schema: "identity", table: "UserAvatars",
                type: "character varying(96)", maxLength: 96, nullable: false,
                oldClrType: typeof(string), oldType: "character varying(48)", oldMaxLength: 48);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            // a name cut short is of no character: whoever had it is shown as who chose none, which is what the older version does with a name it does not know
            migrationBuilder.Sql("""ALTER TABLE identity."UserAvatars" ALTER COLUMN "Look" TYPE character varying(48) USING left("Look", 48);""");
    }
}
