namespace Templete.Domain.Entities;

/// <summary>
/// نصيب مندوب من تكلفة توصيل طلب أو مرتجع، ويرتبط بالسجل المالي الذي حُسب منه.
/// </summary>
public class DeliveryShare : EntityBase
{
    public int? OrderFinancialId { get; set; }
    public OrderFinancial? OrderFinancial { get; set; }

    public int? ReturnOrderFinancialId { get; set; }
    public ReturnOrderFinancial? ReturnOrderFinancial { get; set; }

    public int DeliveryId { get; set; }
    public User Delivery { get; set; } = null!;

    public decimal Amount { get; set; }

    // تُعد الحصة مدفوعة عند قيدها في المحفظة أو إدراجها في تسوية المستحقات.
    public bool IsPaidToDelivery { get; set; }
}
