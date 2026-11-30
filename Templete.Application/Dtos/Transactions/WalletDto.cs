namespace Templete.Application.Dtos;

public class WalletDto : IEntityDto
{
    public int? Id { get; set; }

    public int UserId { get; set; } // معرف المستخدم المرتبط بالمحفظة
    public string UserName { get; set; } = string.Empty; // اسم المستخدم المرتبط بالمحفظة

    public decimal Balance { get; set; } // الرصيد الحالي
    public BalanceDirection BalanceDirection { get; set; }
}

public class WalletTotalsDto
{
    public decimal TotalCredit { get; set; } // إجمالي الفلوس اللي ليك
    public decimal TotalDebit { get; set; }  // إجمالي الفلوس اللي عليك
}
