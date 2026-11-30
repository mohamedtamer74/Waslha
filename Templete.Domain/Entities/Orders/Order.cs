
namespace Templete.Domain.Entities;

/// <summary>
/// يجمع بيانات الطلب والعميل والتسعير، ويربط الطلب بسجل التوصيل والمرتجعات.
/// </summary>
public class Order : EntityBase
{
    public int BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    public int AreaId { get; set; }
    public Area Area { get; set; } = null!;

    // مرجع المندوب المعيّن قبل بدء المحاولات اللاحقة.
    public int? OriginalDeliveryId { get; set; }
    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public int? DeliveryId { get; set; }
    public User? Delivery { get; set; }
    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public DeliveryStatus DeliveryStatus { get; set; }
    public DateTime ScheduledDeliveryDate { get; set; }

    public decimal DeliveryPrice { get; set; } // السعر المسجل للطلب عند تحديد رسوم التوصيل.
    public decimal OrderPrice { get; set; } // قيمة الطلب التي يدخلها التاجر.
    public decimal Total => OrderPrice + DeliveryPrice;

    public PaymentMethod PaymentMethod { get; set; }
    public bool IsOrderPaid { get; set; } = false; // هل تم دفع الطلب بالكامل
    public bool IsDeliveryPaid { get; set; } = false; // هل تم دفع مصاريف التوصيل

    public OrderFinancial OrderFinancial { get; set; } = null!;

    public ICollection<OrderItem> Items { get; set; } = [];
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = [];
    public ICollection<OrderTransferHistory> TransferHistory { get; set; } = [];
    public ICollection<DeliveryAttempt> DeliveryAttempts { get; set; } = [];
    public ICollection<DeliveryCashCollection> DeliveryCashCollections { get; set; } = [];
    public ICollection<ReturnOrder> ReturnOrders { get; set; } = [];
}
