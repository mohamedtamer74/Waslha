namespace Templete.Application.Parameters;

public class WalletRequestDto
{
    public int UserId { get; set; } // معرف المستخدم المرتبط بالمحفظة
    public decimal Amount { get; set; } // المبلغ الذي سيتم إضافته أو خصمه من الرصيد
    public BalanceDirection? Direction { get; set; }
}
