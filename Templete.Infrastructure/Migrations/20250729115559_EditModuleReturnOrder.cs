using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EditModuleReturnOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ReturnOrders_OrderId",
                table: "ReturnOrders");

            migrationBuilder.AddColumn<int>(
                name: "FreeReturnRetries",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "DeliveryPrice",
                table: "ReturnOrders",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryStatus",
                table: "ReturnOrders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeAmount",
                table: "ReturnOrders",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeliveryPaid",
                table: "ReturnOrders",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsOrderPaid",
                table: "ReturnOrders",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Payer",
                table: "ReturnOrders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PaymentMethod",
                table: "ReturnOrders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundAmount",
                table: "ReturnOrders",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryId",
                table: "OrderStatusHistories",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReturnExchangeItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnOrderId = table.Column<int>(type: "int", nullable: false),
                    ItemType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Sensitivity = table.Column<int>(type: "int", nullable: false),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedUserId = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnExchangeItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReturnExchangeItems_ReturnOrders_ReturnOrderId",
                        column: x => x.ReturnOrderId,
                        principalTable: "ReturnOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReturnExchangeItems_Users_CreatedUserId",
                        column: x => x.CreatedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnExchangeItems_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReturnOrderAttempts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnOrderId = table.Column<int>(type: "int", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    AttemptDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsFree = table.Column<bool>(type: "bit", nullable: false),
                    DeliveryPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    Payer = table.Column<int>(type: "int", nullable: false),
                    FailureReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedUserId = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnOrderAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReturnOrderAttempts_ReturnOrders_ReturnOrderId",
                        column: x => x.ReturnOrderId,
                        principalTable: "ReturnOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReturnOrderAttempts_Users_CreatedUserId",
                        column: x => x.CreatedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnOrderAttempts_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReturnOrderFinancials",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnOrderId = table.Column<int>(type: "int", nullable: false),
                    TotalReturnDeliveryCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalRefundToCustomer = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalPaidByCustomer = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalPaidToDelivery = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsRefunded = table.Column<bool>(type: "bit", nullable: false),
                    IsPaidToDelivery = table.Column<bool>(type: "bit", nullable: false),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedUserId = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnOrderFinancials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReturnOrderFinancials_ReturnOrders_ReturnOrderId",
                        column: x => x.ReturnOrderId,
                        principalTable: "ReturnOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnOrderFinancials_Users_CreatedUserId",
                        column: x => x.CreatedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnOrderFinancials_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReturnOrderStatusHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnOrderId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedUserId = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnOrderStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReturnOrderStatusHistories_ReturnOrders_ReturnOrderId",
                        column: x => x.ReturnOrderId,
                        principalTable: "ReturnOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReturnOrderStatusHistories_Users_CreatedUserId",
                        column: x => x.CreatedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnOrderStatusHistories_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrders_OrderId",
                table: "ReturnOrders",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistories_DeliveryId",
                table: "OrderStatusHistories",
                column: "DeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnExchangeItems_CreatedUserId",
                table: "ReturnExchangeItems",
                column: "CreatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnExchangeItems_LastAction",
                table: "ReturnExchangeItems",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnExchangeItems_ModifiedUserId",
                table: "ReturnExchangeItems",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnExchangeItems_ReturnOrderId",
                table: "ReturnExchangeItems",
                column: "ReturnOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderAttempts_CreatedUserId",
                table: "ReturnOrderAttempts",
                column: "CreatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderAttempts_LastAction",
                table: "ReturnOrderAttempts",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderAttempts_ModifiedUserId",
                table: "ReturnOrderAttempts",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderAttempts_ReturnOrderId",
                table: "ReturnOrderAttempts",
                column: "ReturnOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderFinancials_CreatedUserId",
                table: "ReturnOrderFinancials",
                column: "CreatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderFinancials_LastAction",
                table: "ReturnOrderFinancials",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderFinancials_ModifiedUserId",
                table: "ReturnOrderFinancials",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderFinancials_ReturnOrderId",
                table: "ReturnOrderFinancials",
                column: "ReturnOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderStatusHistories_CreatedUserId",
                table: "ReturnOrderStatusHistories",
                column: "CreatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderStatusHistories_LastAction",
                table: "ReturnOrderStatusHistories",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderStatusHistories_ModifiedUserId",
                table: "ReturnOrderStatusHistories",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderStatusHistories_ReturnOrderId",
                table: "ReturnOrderStatusHistories",
                column: "ReturnOrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderStatusHistories_Users_DeliveryId",
                table: "OrderStatusHistories",
                column: "DeliveryId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderStatusHistories_Users_DeliveryId",
                table: "OrderStatusHistories");

            migrationBuilder.DropTable(
                name: "ReturnExchangeItems");

            migrationBuilder.DropTable(
                name: "ReturnOrderAttempts");

            migrationBuilder.DropTable(
                name: "ReturnOrderFinancials");

            migrationBuilder.DropTable(
                name: "ReturnOrderStatusHistories");

            migrationBuilder.DropIndex(
                name: "IX_ReturnOrders_OrderId",
                table: "ReturnOrders");

            migrationBuilder.DropIndex(
                name: "IX_OrderStatusHistories_DeliveryId",
                table: "OrderStatusHistories");

            migrationBuilder.DropColumn(
                name: "FreeReturnRetries",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "DeliveryPrice",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "DeliveryStatus",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "ExchangeAmount",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "IsDeliveryPaid",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "IsOrderPaid",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "Payer",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "RefundAmount",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "DeliveryId",
                table: "OrderStatusHistories");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrders_OrderId",
                table: "ReturnOrders",
                column: "OrderId",
                unique: true);
        }
    }
}
