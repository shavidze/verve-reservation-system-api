using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Javshani.Persistence.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class AddEhrDoctorIdentityAndPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "VisitRecordProcedure",
                type: "decimal(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SpecialistId",
                table: "VisitRecordAccessLog",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "Specialist",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalNumber",
                table: "Specialist",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Specialist_PersonalNumber",
                table: "Specialist",
                column: "PersonalNumber",
                unique: true,
                filter: "[PersonalNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Specialist_PersonalNumber",
                table: "Specialist");

            migrationBuilder.DropColumn(
                name: "Price",
                table: "VisitRecordProcedure");

            migrationBuilder.DropColumn(
                name: "SpecialistId",
                table: "VisitRecordAccessLog");

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "Specialist");

            migrationBuilder.DropColumn(
                name: "PersonalNumber",
                table: "Specialist");
        }
    }
}
