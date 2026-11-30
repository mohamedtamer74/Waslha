namespace Templete.Domain.Entities;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// قيد تحصيل يخص المندوب ويرتبط في مسار التسجيل الحالي بطلب عادي أو مرتجع.
/// </summary>
public class DeliveryCashCollection : EntityBase
{
    public int DeliveryId { get; set; }
    public User Delivery { get; set; } = null!;

    public int? OrderId { get; set; }
    public Order? Order { get; set; }

    public int? ReturnOrderId { get; set; }
    public ReturnOrder? ReturnOrder { get; set; }

    public decimal AmountCollected { get; set; }
    public DeliveryCashKind Kind { get; set; }
    public DateTime CollectionDate { get; set; }
    public string? Note { get; set; }

    public int? DeliveryShareId { get; set; }
    public DeliveryShare? DeliveryShare { get; set; }

    public int? SettlementId { get; set; }
    public Settlement? Settlement { get; set; }

    // يكشف الحفظ إذا تغيرت حالة التسوية منذ قراءة القيد.
    [ConcurrencyCheck]
    public bool IsSettled { get; set; }
}
