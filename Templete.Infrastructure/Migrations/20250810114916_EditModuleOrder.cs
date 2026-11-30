using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EditModuleOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OriginalDeliveryId",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompanyPaymentDate",
                table: "OrderFinancials",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CompanyShare",
                table: "OrderFinancials",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsCompanyPaid",
                table: "OrderFinancials",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OriginalDeliveryId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CompanyPaymentDate",
                table: "OrderFinancials");

            migrationBuilder.DropColumn(
                name: "CompanyShare",
                table: "OrderFinancials");

            migrationBuilder.DropColumn(
                name: "IsCompanyPaid",
                table: "OrderFinancials");
        }
    }
}
