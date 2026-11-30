using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DropRelationSelfInUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Users_ModifiedUserId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_ModifiedUserId",
                table: "Users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Users_ModifiedUserId",
                table: "Users",
                column: "ModifiedUserId",
                unique: true,
                filter: "[ModifiedUserId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Users_ModifiedUserId",
                table: "Users",
                column: "ModifiedUserId",
                principalTable: "Users",
                principalColumn: "Id");
        }
    }
}
