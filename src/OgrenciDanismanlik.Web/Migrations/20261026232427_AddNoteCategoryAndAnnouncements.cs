using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OgrenciDanismanlik.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddNoteCategoryAndAnnouncements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Category",
                table: "AdvisorNotes",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "AdvisorAnnouncements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdvisorId = table.Column<int>(type: "int", nullable: false),
                    TargetStudentId = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdvisorAnnouncements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdvisorAnnouncements_Advisors_AdvisorId",
                        column: x => x.AdvisorId,
                        principalTable: "Advisors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdvisorAnnouncements_Students_TargetStudentId",
                        column: x => x.TargetStudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorAnnouncements_AdvisorId",
                table: "AdvisorAnnouncements",
                column: "AdvisorId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorAnnouncements_TargetStudentId",
                table: "AdvisorAnnouncements",
                column: "TargetStudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdvisorAnnouncements");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "AdvisorNotes");
        }
    }
}
