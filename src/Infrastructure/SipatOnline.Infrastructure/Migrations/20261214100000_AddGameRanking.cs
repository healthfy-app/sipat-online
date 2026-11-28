using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The games ranking: a game says whether it counts, each game played keeps its best points and stars, which game
    /// it was and whether the participant liked it, the first answer to each question is kept, and the company keeps
    /// what its participants see of the ranking.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261214100000_AddGameRanking")]
    public partial class AddGameRanking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "CountsForRanking", schema: "learning", table: "GameModules",
                type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.AddColumn<int>(name: "Score", schema: "learning", table: "LearningActivityOutcomes",
                type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<int>(name: "Stars", schema: "learning", table: "LearningActivityOutcomes",
                type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<Guid>(name: "GameModuleId", schema: "learning", table: "LearningActivityOutcomes",
                type: "uuid", nullable: true);
            migrationBuilder.AddColumn<bool>(name: "Liked", schema: "learning", table: "LearningActivityOutcomes",
                type: "boolean", nullable: true);
            migrationBuilder.CreateIndex(name: "IX_LearningActivityOutcomes_GameModuleId", schema: "learning",
                table: "LearningActivityOutcomes", column: "GameModuleId");

            migrationBuilder.CreateTable(
                name: "GameQuestionAnswers",
                schema: "learning",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    GameModuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionIndex = table.Column<int>(type: "integer", nullable: false),
                    Correct = table.Column<bool>(type: "boolean", nullable: false),
                    Chosen = table.Column<int>(type: "integer", nullable: true),
                    AnsweredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_GameQuestionAnswers", item => new { item.TenantId, item.ParticipantId, item.GameModuleId, item.QuestionIndex }));
            migrationBuilder.CreateIndex(name: "IX_GameQuestionAnswers_TenantId_GameModuleId", schema: "learning",
                table: "GameQuestionAnswers", columns: new[] { "TenantId", "GameModuleId" });

            migrationBuilder.AddColumn<bool>(name: "RankingHidden", schema: "tenancy", table: "Tenants",
                type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<bool>(name: "RankingGroupsHidden", schema: "tenancy", table: "Tenants",
                type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<bool>(name: "RankingFirstNameOnly", schema: "tenancy", table: "Tenants",
                type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<string>(name: "RankingPrize", schema: "tenancy", table: "Tenants",
                type: "character varying(200)", maxLength: 200, nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "RankingPrize", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropColumn(name: "RankingFirstNameOnly", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropColumn(name: "RankingGroupsHidden", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropColumn(name: "RankingHidden", schema: "tenancy", table: "Tenants");
            migrationBuilder.DropTable(name: "GameQuestionAnswers", schema: "learning");
            migrationBuilder.DropIndex(name: "IX_LearningActivityOutcomes_GameModuleId", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "Liked", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "GameModuleId", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "Stars", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "Score", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "CountsForRanking", schema: "learning", table: "GameModules");
        }
    }
}
