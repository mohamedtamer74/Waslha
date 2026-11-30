namespace Templete.Domain.Entities;

/// <summary>
/// محاولة توصيل مرتبطة بطلب، تحفظ رقم المحاولة ورسومها ومن يتحملها.
/// </summary>
public class DeliveryAttempt : EntityBase
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int? DeliveryId { get; set; }
    public User? Delivery { get; set; }

    public int AttemptNumber { get; set; } // رقم المحاولة (1, 2, 3, ...)
    public DateTime AttemptDate { get; set; } = DateTime.Now;
    public bool IsFree { get; set; } // هل سُجلت المحاولة ضمن المحاولات المجانية؟
    public decimal DeliveryPrice { get; set; } // الرسوم المسجلة لهذه المحاولة.
    public bool IsPaid { get; set; } = false; // هل تم دفع مصاريف التوصيل لهذه المحاولة
    public Payer Payer { get; set; }
    public string? FailureReason { get; set; }
}
