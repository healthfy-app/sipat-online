using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// Whether a comment is a question of a participant is decided when it is written, and kept beside it: the questions
    /// waiting for an answer were looked for in the text of every comment of the company, on every visit of who moderates.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204140000_AddCommentQuestions")]
    public partial class AddCommentQuestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "IsQuestion", schema: "comments", table: "Comments", type: "boolean", nullable: false, defaultValue: false);

            // what was written until today, by the rule of CommentEntry.IsQuestion
            migrationBuilder.Sql("""
                UPDATE comments."Comments" SET "IsQuestion" = TRUE
                WHERE "ParentId" IS NULL AND NOT "FromCompany" AND NOT "FromOperation" AND strpos("Body", '?') > 0;
                """);

            migrationBuilder.CreateIndex(name: "IX_Comments_Questions", schema: "comments", table: "Comments", columns: ["TenantId", "Id"], filter: "\"IsQuestion\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_Comments_Questions", schema: "comments", table: "Comments");
            migrationBuilder.DropColumn(name: "IsQuestion", schema: "comments", table: "Comments");
        }
    }
}
