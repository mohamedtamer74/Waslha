using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryCashCollection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeliveryCashCollection",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeliveryId = table.Column<int>(type: "int", nullable: false),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    AmountCollected = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CollectionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsSettled = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedUserId = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryCashCollection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryCashCollection_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeliveryCashCollection_Users_CreatedUserId",
                        column: x => x.CreatedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeliveryCashCollection_Users_DeliveryId",
                        column: x => x.DeliveryId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeliveryCashCollection_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_CreatedUserId",
                table: "DeliveryCashCollection",
                column: "CreatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_DeliveryId",
                table: "DeliveryCashCollection",
                column: "DeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_LastAction",
                table: "DeliveryCashCollection",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_ModifiedUserId",
                table: "DeliveryCashCollection",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_OrderId",
                table: "DeliveryCashCollection",
                column: "OrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeliveryCashCollection");
        }
    }
}
