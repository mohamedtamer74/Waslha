namespace Templete.Application.Dtos;

public class DeliveryCashCollectionDto : IEntityDto
{
    public int? Id { get; set; } // معرف التحصيل النقدي للتوصيل
    public int? OrderId { get; set; } // معرف الطلب المرتبط بالتحصيل
    public int? ReturnOrderId { get; set; }
    public int DeliveryId { get; set; } // معرف التوصيل المرتبط بالتحصيل
    public string DeliveryName { get; set; } = string.Empty; // اسم المستخدم للتوصيل
    public decimal AmountCollected { get; set; } // المبلغ الذي تم جمعه
    public bool IsSettled { get; set; } // حالة التسوية
    public DeliveryCashKind Kind { get; set; }
    public int? SettlementId { get; set; }
    public DateTime CollectionDate { get; set; }
}

public class DeliveryCashCollectionFilterDto
{
    public int UserId { get; set; } // معرف المستخدم الذي يجمع التحصيلات
    public bool? IsSettled { get; set; } // حالة التسوية للتحصيلات
    public DeliveryCashKind? Kind { get; set; }
    public DateTime From { get; set; } // تاريخ البداية لتصفية التحصيلات
    public DateTime To { get; set; } // تاريخ النهاية لتصفية التحصيلات
}
