namespace Templete.Core.Enums;

public enum BalanceDirection
{
    Balanced = 0, // معناه ان الحساب متوازن، لا يوجد رصيد دائن أو مدين
    Credit = 1, // معناه ان الحساب دائن، أي أن الرصيد الحالي للحساب أكبر من الصفر
    Debit = 2 // معناه ان الحساب مدين، أي أن الرصيد الحالي للحساب أقل من الصفر
}

public static class BalanceDirections
{
    public static BalanceDirection FromSigned(decimal amount) =>
        amount > 0m ? BalanceDirection.Credit : amount < 0m ? BalanceDirection.Debit : BalanceDirection.Balanced;
}
