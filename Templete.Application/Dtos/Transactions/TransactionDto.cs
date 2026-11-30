namespace Templete.Application.Dtos;

public class TransactionDto : IEntityDto
{
    public int? Id { get; set; } // معرف المعاملة
    public int WalletId { get; set; } // معرف المحفظة المرتبطة بالمعاملة
    public string UserName { get; set; } = string.Empty; // اسم المستخدم المرتبط بالمعاملة
    public DateTime TransactionDate { get; set; } // تاريخ المعاملة
    public decimal Amount { get; set; } // المبلغ المالي للمعاملة
    public TransactionType Type { get; set; }
    public string? Note { get; set; } // ملاحظات إضافية حول المعاملة
    public bool IsSettled { get; set; } // حالة التسوية للمعاملة
    public int? SettlementId { get; set; }
    public bool IsSettlementAdjustment { get; set; }
}

public class TransactionFilterDto
{
    public int UserId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public bool? IsSettled { get; set; } = null;
}
