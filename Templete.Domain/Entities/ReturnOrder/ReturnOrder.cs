
namespace Templete.Domain.Entities;

/// <summary>
/// طلب إرجاع كامل أو جزئي أو استبدال، يربط الطلب الأصلي ببنود المرتجع وحركة التوصيل والحسابات.
/// </summary>
public class ReturnOrder : EntityBase
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    // مرجع المندوب المعيّن للمرتجع قبل بدء المحاولات اللاحقة.
    public int? OriginalDeliveryId { get; set; }
    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public int? DeliveryId { get; set; }
    public User? Delivery { get; set; }

    // نوع المرتجع مستقل عن المرحلة التي وصل إليها المندوب.
    public OrderReturnStatus ReturnStatus { get; set; }
    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public ReturnDeliveryStatus DeliveryStatus { get; set; }
    public string? Reason { get; set; }

    public decimal DeliveryPrice { get; set; } // مصاريف التوصيل اللي هيتخصم من التاجر
    public decimal RefundAmount { get; set; } // المبلغ اللي هيرجع للعميل, وهيتسحب من فلوس التاجر
    public decimal ExchangeAmount { get; set; } // المبلغ اللي هيدفعه العميل لو فيه استبدال، وهيتحط في حساب التاجر

    public PaymentMethodReturn PaymentMethod { get; set; }
    public Payer Payer { get; set; }

    public bool IsRefunded { get; set; } = false; // هل تم رد المبلغ للعميل
    public bool IsExchangePaid { get; set; } = false; // هل تم دفع مبلغ الاستبدال
    public bool IsDeliveryPaid { get; set; } = false; // هل تم دفع مصاريف التوصيل

    public ReturnOrderFinancial ReturnOrderFinancial { get; set; } = null!;

    public ICollection<ReturnOrderItem> ReturnItems { get; set; } = [];
    public ICollection<ReturnExchangeItem> ExchangeItems { get; set; } = []; // العناصر الجديدة اللي رايحة
    public ICollection<ReturnOrderStatusHistory> StatusHistory { get; set; } = []; // تاريخ الحالة
    public ICollection<ReturnOrderAttempt> ReturnAttempts { get; set; } = []; // محاولات التوصيل
    public ICollection<DeliveryCashCollection> DeliveryCashCollections { get; set; } = []; // تحصيلات السائق لو فيه كاش كولكشن
}
