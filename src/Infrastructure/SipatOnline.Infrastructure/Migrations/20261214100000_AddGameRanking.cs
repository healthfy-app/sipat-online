using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The games ranking: a game says whether it counts, each game played keeps its best points and stars and which game
    /// it was, and the company keeps what its participants see of the ranking.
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
            migrationBuilder.CreateIndex(name: "IX_LearningActivityOutcomes_GameModuleId", schema: "learning",
                table: "LearningActivityOutcomes", column: "GameModuleId");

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
            migrationBuilder.DropIndex(name: "IX_LearningActivityOutcomes_GameModuleId", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "GameModuleId", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "Stars", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "Score", schema: "learning", table: "LearningActivityOutcomes");
            migrationBuilder.DropColumn(name: "CountsForRanking", schema: "learning", table: "GameModules");
        }
    }
}
