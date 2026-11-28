using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OgrenciDanismanlik.Web.Migrations
{
    /// <inheritdoc />
    public partial class V2SystemOverhaul : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PasswordHash",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "NationalId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "Nationality",
                table: "StudentPersonalInfos");

            migrationBuilder.AddColumn<bool>(
                name: "CanGraduate",
                table: "Students",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasNonReportedIssue",
                table: "StudentHealthInfos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDisasterVictim",
                table: "StudentHealthInfos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsNationalAthlete",
                table: "StudentHealthInfos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "NonReportedIssueDescription",
                table: "StudentHealthInfos",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FamilyCity",
                table: "StudentFamilyInfos",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "KykScholarshipAmount",
                table: "StudentFamilyInfos",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReceivesKykScholarship",
                table: "StudentFamilyInfos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "WorkType",
                table: "StudentFamilyInfos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "AuthorName",
                table: "AdvisorNotes",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "MeetingDate",
                table: "AdvisorNotes",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETDATE()");

            migrationBuilder.AddColumn<string>(
                name: "Subject",
                table: "AdvisorNotes",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "StudentScholarships",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    InstitutionName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MonthlyAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentScholarships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentScholarships_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SystemSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicYear = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SemesterName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SemesterStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SemesterEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ActiveDepartmentCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NetMinimumWage = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IncomeRatio1Percent = table.Column<int>(type: "int", nullable: false),
                    IncomeRatio1Points = table.Column<int>(type: "int", nullable: false),
                    IncomeRatio2Percent = table.Column<int>(type: "int", nullable: false),
                    IncomeRatio2Points = table.Column<int>(type: "int", nullable: false),
                    IncomeRatio3Percent = table.Column<int>(type: "int", nullable: false),
                    IncomeRatio3Points = table.Column<int>(type: "int", nullable: false),
                    IncomeRatio4Percent = table.Column<int>(type: "int", nullable: false),
                    IncomeRatio4Points = table.Column<int>(type: "int", nullable: false),
                    IncomeAboveRatio4Points = table.Column<int>(type: "int", nullable: false),
                    MaxFamilyPoints = table.Column<int>(type: "int", nullable: false),
                    BothParentsDeceasedOrOrphanagePoints = table.Column<int>(type: "int", nullable: false),
                    OneParentDeceasedPoints = table.Column<int>(type: "int", nullable: false),
                    ParentsDivorcedPoints = table.Column<int>(type: "int", nullable: false),
                    DisabledFamilyMemberPoints = table.Column<int>(type: "int", nullable: false),
                    MaxHousingPoints = table.Column<int>(type: "int", nullable: false),
                    FamilyRentPoints = table.Column<int>(type: "int", nullable: false),
                    FamilyMortgagePoints = table.Column<int>(type: "int", nullable: false),
                    StudentPrivateDormOrRentPoints = table.Column<int>(type: "int", nullable: false),
                    StudentKykDormPoints = table.Column<int>(type: "int", nullable: false),
                    StudentWithFamilyPoints = table.Column<int>(type: "int", nullable: false),
                    MaxSiblingPoints = table.Column<int>(type: "int", nullable: false),
                    UnivSiblingPoints = table.Column<int>(type: "int", nullable: false),
                    MaxUnivSiblingPoints = table.Column<int>(type: "int", nullable: false),
                    K12SiblingPoints = table.Column<int>(type: "int", nullable: false),
                    MaxK12SiblingPoints = table.Column<int>(type: "int", nullable: false),
                    NoScholarshipNoWorkPoints = table.Column<int>(type: "int", nullable: false),
                    OnlyLoanPoints = table.Column<int>(type: "int", nullable: false),
                    PartTimeWorkPoints = table.Column<int>(type: "int", nullable: false),
                    HasScholarshipPoints = table.Column<int>(type: "int", nullable: false),
                    FullTimeWorkPoints = table.Column<int>(type: "int", nullable: false),
                    Gpa300PlusOrNewPoints = table.Column<int>(type: "int", nullable: false),
                    Gpa250To299Points = table.Column<int>(type: "int", nullable: false),
                    Gpa200To249Points = table.Column<int>(type: "int", nullable: false),
                    GpaBelow200Points = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemSettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentScholarships_StudentId",
                table: "StudentScholarships",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentScholarships");

            migrationBuilder.DropTable(
                name: "SystemSettings");

            migrationBuilder.DropColumn(
                name: "CanGraduate",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "HasNonReportedIssue",
                table: "StudentHealthInfos");

            migrationBuilder.DropColumn(
                name: "IsDisasterVictim",
                table: "StudentHealthInfos");

            migrationBuilder.DropColumn(
                name: "IsNationalAthlete",
                table: "StudentHealthInfos");

            migrationBuilder.DropColumn(
                name: "NonReportedIssueDescription",
                table: "StudentHealthInfos");

            migrationBuilder.DropColumn(
                name: "FamilyCity",
                table: "StudentFamilyInfos");

            migrationBuilder.DropColumn(
                name: "KykScholarshipAmount",
                table: "StudentFamilyInfos");

            migrationBuilder.DropColumn(
                name: "ReceivesKykScholarship",
                table: "StudentFamilyInfos");

            migrationBuilder.DropColumn(
                name: "WorkType",
                table: "StudentFamilyInfos");

            migrationBuilder.DropColumn(
                name: "AuthorName",
                table: "AdvisorNotes");

            migrationBuilder.DropColumn(
                name: "MeetingDate",
                table: "AdvisorNotes");

            migrationBuilder.DropColumn(
                name: "Subject",
                table: "AdvisorNotes");

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NationalId",
                table: "Students",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Nationality",
                table: "StudentPersonalInfos",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }
    }
}
