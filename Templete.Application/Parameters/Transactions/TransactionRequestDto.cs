namespace Templete.Application.Parameters;

public class TransactionRequestDto
{
    public int UserId { get; set; } // معرف المستخدم المرتبط بالمعاملة
    public decimal Amount { get; set; } // المبلغ الذي سيتم إضافته أو خصمه
    public string? Note { get; set; } // ملاحظة اختيارية للمعاملة
}