using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EditModuleReturnOrderAndAddDeliveryId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryShare_OrderFinancials_OrderFinancialId",
                table: "DeliveryShare");

            migrationBuilder.DropColumn(
                name: "IsPaidToDelivery",
                table: "ReturnOrderFinancials");

            migrationBuilder.DropColumn(
                name: "TotalPaidToDelivery",
                table: "ReturnOrderFinancials");

            migrationBuilder.AddColumn<int>(
                name: "DeliveryId",
                table: "ReturnOrderAttempts",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "OrderFinancialId",
                table: "DeliveryShare",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "ReturnOrderFinancialId",
                table: "DeliveryShare",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderAttempts_DeliveryId",
                table: "ReturnOrderAttempts",
                column: "DeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShare_ReturnOrderFinancialId",
                table: "DeliveryShare",
                column: "ReturnOrderFinancialId");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryShare_OrderFinancials_OrderFinancialId",
                table: "DeliveryShare",
                column: "OrderFinancialId",
                principalTable: "OrderFinancials",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryShare_ReturnOrderFinancials_ReturnOrderFinancialId",
                table: "DeliveryShare",
                column: "ReturnOrderFinancialId",
                principalTable: "ReturnOrderFinancials",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReturnOrderAttempts_Users_DeliveryId",
                table: "ReturnOrderAttempts",
                column: "DeliveryId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryShare_OrderFinancials_OrderFinancialId",
                table: "DeliveryShare");

            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryShare_ReturnOrderFinancials_ReturnOrderFinancialId",
                table: "DeliveryShare");

            migrationBuilder.DropForeignKey(
                name: "FK_ReturnOrderAttempts_Users_DeliveryId",
                table: "ReturnOrderAttempts");

            migrationBuilder.DropIndex(
                name: "IX_ReturnOrderAttempts_DeliveryId",
                table: "ReturnOrderAttempts");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryShare_ReturnOrderFinancialId",
                table: "DeliveryShare");

            migrationBuilder.DropColumn(
                name: "DeliveryId",
                table: "ReturnOrderAttempts");

            migrationBuilder.DropColumn(
                name: "ReturnOrderFinancialId",
                table: "DeliveryShare");

            migrationBuilder.AddColumn<bool>(
                name: "IsPaidToDelivery",
                table: "ReturnOrderFinancials",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalPaidToDelivery",
                table: "ReturnOrderFinancials",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<int>(
                name: "OrderFinancialId",
                table: "DeliveryShare",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryShare_OrderFinancials_OrderFinancialId",
                table: "DeliveryShare",
                column: "OrderFinancialId",
                principalTable: "OrderFinancials",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
