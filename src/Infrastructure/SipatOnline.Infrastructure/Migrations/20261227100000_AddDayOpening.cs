using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>
    /// The days of a training can open each on its own date: the training says whether they do, and each delivered day
    /// when it opens. Every training there is goes on with all its days open.
    /// </summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20261227100000_AddDayOpening")]
    public partial class AddDayOpening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OpensByDay",
                schema: "learning",
                table: "PlatformCourses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "OpensOn",
                schema: "learning",
                table: "LearningTracks",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "OpensOn", schema: "learning", table: "LearningTracks");
            migrationBuilder.DropColumn(name: "OpensByDay", schema: "learning", table: "PlatformCourses");
        }
    }
}
