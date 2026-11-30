using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EditModuleReturnOrderAndFinancial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OriginalDeliveryId",
                table: "ReturnOrders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CompanyShare",
                table: "ReturnOrderFinancials",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsPaidToCompany",
                table: "ReturnOrderFinancials",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaidToCompanyDate",
                table: "ReturnOrderFinancials",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OriginalDeliveryId",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "CompanyShare",
                table: "ReturnOrderFinancials");

            migrationBuilder.DropColumn(
                name: "IsPaidToCompany",
                table: "ReturnOrderFinancials");

            migrationBuilder.DropColumn(
                name: "PaidToCompanyDate",
                table: "ReturnOrderFinancials");
        }
    }
}
