using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// A game before the first video of a day says which day it opens. Until now its place was only a count of videos, the same
    /// of a game after the last video of the day before, and that is where it was read back. Rows already saved stay as they are.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270204150000_AddGameThatOpensALesson")]
    public partial class AddGameThatOpensALesson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OpensLessonId",
                schema: "learning",
                table: "PlatformCourseModuleLinks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlatformCourseModuleLinks_OpensLessonId",
                schema: "learning",
                table: "PlatformCourseModuleLinks",
                column: "OpensLessonId");

            migrationBuilder.AddForeignKey(
                name: "FK_PlatformCourseModuleLinks_PlatformCourseLessons_OpensLesson~",
                schema: "learning",
                table: "PlatformCourseModuleLinks",
                column: "OpensLessonId",
                principalSchema: "learning",
                principalTable: "PlatformCourseLessons",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PlatformCourseModuleLinks_PlatformCourseLessons_OpensLesson~",
                schema: "learning",
                table: "PlatformCourseModuleLinks");

            migrationBuilder.DropIndex(
                name: "IX_PlatformCourseModuleLinks_OpensLessonId",
                schema: "learning",
                table: "PlatformCourseModuleLinks");

            migrationBuilder.DropColumn(
                name: "OpensLessonId",
                schema: "learning",
                table: "PlatformCourseModuleLinks");
        }
    }
}
