
namespace Templete.Domain.Entities;

public class ReturnOrderStatusHistory : EntityBase
{
    public int ReturnOrderId { get; set; }
    public ReturnOrder ReturnOrder { get; set; } = null!;

    public int? DeliveryId { get; set; }
    public User? Delivery { get; set; }

    public ReturnDeliveryStatus Status { get; set; }
    public string? Notes { get; set; }
}
