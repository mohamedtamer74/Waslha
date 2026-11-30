using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EditModuleReturn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveryShare",
                table: "OrderFinancials");

            migrationBuilder.DropColumn(
                name: "IsPaidToDelivery",
                table: "OrderFinancials");

            migrationBuilder.AddColumn<int>(
                name: "DeliveryId",
                table: "DeliveryAttempts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DeliveryShare",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderFinancialId = table.Column<int>(type: "int", nullable: false),
                    DeliveryId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsPaidToDelivery = table.Column<bool>(type: "bit", nullable: false),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedUserId = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryShare", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryShare_OrderFinancials_OrderFinancialId",
                        column: x => x.OrderFinancialId,
                        principalTable: "OrderFinancials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeliveryShare_Users_CreatedUserId",
                        column: x => x.CreatedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeliveryShare_Users_DeliveryId",
                        column: x => x.DeliveryId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeliveryShare_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryAttempts_DeliveryId",
                table: "DeliveryAttempts",
                column: "DeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShare_CreatedUserId",
                table: "DeliveryShare",
                column: "CreatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShare_DeliveryId",
                table: "DeliveryShare",
                column: "DeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShare_LastAction",
                table: "DeliveryShare",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShare_ModifiedUserId",
                table: "DeliveryShare",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShare_OrderFinancialId",
                table: "DeliveryShare",
                column: "OrderFinancialId");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryAttempts_Users_DeliveryId",
                table: "DeliveryAttempts",
                column: "DeliveryId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryAttempts_Users_DeliveryId",
                table: "DeliveryAttempts");

            migrationBuilder.DropTable(
                name: "DeliveryShare");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryAttempts_DeliveryId",
                table: "DeliveryAttempts");

            migrationBuilder.DropColumn(
                name: "DeliveryId",
                table: "DeliveryAttempts");

            migrationBuilder.AddColumn<decimal>(
                name: "DeliveryShare",
                table: "OrderFinancials",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsPaidToDelivery",
                table: "OrderFinancials",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
