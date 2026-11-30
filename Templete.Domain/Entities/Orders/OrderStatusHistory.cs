namespace Templete.Domain.Entities;

public class OrderStatusHistory : EntityBase
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int? DeliveryId { get; set; }
    public User? Delivery { get; set; } // الموصل اللي كان مسؤول عن الأوردر في الحالة دي

    public DeliveryStatus Status { get; set; }

    public string? Note { get; set; }
    public string? Reason { get; set; }
}
