namespace Templete.Domain.Entities;

/// <summary>
/// بند محفوظ ضمن المرتجع بوصفه وكميته وقت تسجيله.
/// </summary>
public class ReturnOrderItem : EntityBase
{
    public int ReturnOrderId { get; set; }
    public ReturnOrder ReturnOrder { get; set; } = null!;

    // وصف البند المسجل حالياً، ويجوز أن يتكرر الوصف في أكثر من سطر من الطلب.
    public string ItemType { get; set; } = null!;
    public int QuantityReturned { get; set; }
    public ItemSensitivity Sensitivity { get; set; }
}
