
namespace Templete.Domain.Entities;

public class ReturnOrderAttempt : EntityBase
{
    public int ReturnOrderId { get; set; }
    public ReturnOrder ReturnOrder { get; set; } = null!;

    public int? DeliveryId { get; set; } // معرف التوصيل إذا كان موجودًا
    public User? Delivery { get; set; } // معلومات التوصيل إذا كان موجودًا

    public int AttemptNumber { get; set; } // رقم المحاولة
    public DateTime AttemptDate { get; set; } = DateTime.Now; // تاريخ المحاولة
    public bool IsFree { get; set; } // بناءً على عدد المحاولات المسموح بها
    public decimal DeliveryPrice { get; set; }
    public bool IsPaid { get; set; } = false;
    public Payer Payer { get; set; }
    public string? FailureReason { get; set; } // السبب في فشل المحاولة (مثلاً: العميل غير موجود)
}
