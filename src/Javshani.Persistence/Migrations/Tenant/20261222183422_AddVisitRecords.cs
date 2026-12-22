using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Javshani.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class AddVisitRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NcspCode",
                table: "Service",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "Client",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasNoPersonalNumber",
                table: "Client",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PersonalNumber",
                table: "Client",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "VisitRecord",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AppointmentId = table.Column<int>(type: "int", nullable: false),
                    PrimaryDiagnosis = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SecondaryDiagnoses = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ExemptReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ExternalNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    UpdatedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitRecord", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VisitRecord_Appointment_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VisitRecordProcedure",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitRecordId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NcspCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitRecordProcedure", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VisitRecordProcedure_VisitRecord_VisitRecordId",
                        column: x => x.VisitRecordId,
                        principalTable: "VisitRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Client_PersonalNumber",
                table: "Client",
                column: "PersonalNumber",
                unique: true,
                filter: "[PersonalNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_VisitRecord_AppointmentId",
                table: "VisitRecord",
                column: "AppointmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VisitRecord_Status",
                table: "VisitRecord",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_VisitRecordProcedure_VisitRecordId",
                table: "VisitRecordProcedure",
                column: "VisitRecordId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VisitRecordProcedure");

            migrationBuilder.DropTable(
                name: "VisitRecord");

            migrationBuilder.DropIndex(
                name: "IX_Client_PersonalNumber",
                table: "Client");

            migrationBuilder.DropColumn(
                name: "NcspCode",
                table: "Service");

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "Client");

            migrationBuilder.DropColumn(
                name: "HasNoPersonalNumber",
                table: "Client");

            migrationBuilder.DropColumn(
                name: "PersonalNumber",
                table: "Client");
        }
    }
}
