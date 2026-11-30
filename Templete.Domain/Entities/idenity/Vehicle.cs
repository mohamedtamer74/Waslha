namespace Templete.Domain.Entities;

public class Vehicle : EntityBase
{
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string PlateNumber { get; set; } = null!;
    public int DeliveryId { get; set; }
    public User Delivery { get; set; } = null!;
}
