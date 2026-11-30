using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StoreAmountsWithBalanceDirection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BalanceDirection",
                table: "Wallets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Direction",
                table: "Settlements",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // يُنفّذ بعد إضافة الأعمدة حتى يعمل أيضًا داخل ملف الترحيل بصيغة الاستعلامات.
            migrationBuilder.Sql("""
                EXEC(N'
                    UPDATE [Wallets]
                    SET [BalanceDirection] = CASE WHEN [Balance] < 0 THEN 2 WHEN [Balance] > 0 THEN 1 ELSE 0 END,
                        [Balance] = ABS([Balance]);

                    UPDATE [Settlements]
                    SET [Direction] = CASE WHEN [TotalAmount] < 0 THEN 2 WHEN [TotalAmount] > 0 THEN 1 ELSE 0 END,
                        [TotalAmount] = ABS([TotalAmount]);

                    ALTER TABLE [Wallets] ADD CONSTRAINT [CK_Wallet_BalanceDirection]
                        CHECK (([Balance] = 0 AND [BalanceDirection] = 0) OR ([Balance] > 0 AND [BalanceDirection] IN (1, 2)));
                    ALTER TABLE [Settlements] ADD CONSTRAINT [CK_Settlement_AmountDirection]
                        CHECK (([TotalAmount] = 0 AND [Direction] = 0) OR ([TotalAmount] > 0 AND [Direction] IN (1, 2)));
                ');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Wallet_BalanceDirection",
                table: "Wallets");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Settlement_AmountDirection",
                table: "Settlements");

            migrationBuilder.Sql("""
                UPDATE [Wallets] SET [Balance] = -[Balance] WHERE [BalanceDirection] = 2;
                UPDATE [Settlements] SET [TotalAmount] = -[TotalAmount] WHERE [Direction] = 2;
                """);

            migrationBuilder.DropColumn(
                name: "BalanceDirection",
                table: "Wallets");

            migrationBuilder.DropColumn(
                name: "Direction",
                table: "Settlements");
        }
    }
}
