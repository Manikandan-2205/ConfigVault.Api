using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfigVault.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameEnvironmentsToDevTestProd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "Environments",
                keyColumn: "EnvironmentId",
                keyValue: 1,
                column: "Name",
                value: "Dev");

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "Environments",
                keyColumn: "EnvironmentId",
                keyValue: 2,
                column: "Name",
                value: "Test");

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "Environments",
                keyColumn: "EnvironmentId",
                keyValue: 3,
                column: "Name",
                value: "Prod");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "Environments",
                keyColumn: "EnvironmentId",
                keyValue: 1,
                column: "Name",
                value: "DEV");

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "Environments",
                keyColumn: "EnvironmentId",
                keyValue: 2,
                column: "Name",
                value: "UAT");

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "Environments",
                keyColumn: "EnvironmentId",
                keyValue: 3,
                column: "Name",
                value: "PROD");
        }
    }
}
