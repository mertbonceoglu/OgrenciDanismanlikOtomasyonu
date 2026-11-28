using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OgrenciDanismanlik.Web.Migrations
{
    /// <inheritdoc />
    public partial class V3UiAndFormRefinements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmploymentStatus",
                table: "StudentParents",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OtherScholarshipAmount",
                table: "StudentFamilyInfos",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReceivesOtherScholarship",
                table: "StudentFamilyInfos",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmploymentStatus",
                table: "StudentParents");

            migrationBuilder.DropColumn(
                name: "OtherScholarshipAmount",
                table: "StudentFamilyInfos");

            migrationBuilder.DropColumn(
                name: "ReceivesOtherScholarship",
                table: "StudentFamilyInfos");
        }
    }
}
