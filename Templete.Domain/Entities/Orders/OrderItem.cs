namespace Templete.Domain.Entities;

public class OrderItem : EntityBase
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public string ItemType { get; set; } = null!;
    public int Quantity { get; set; }
    public ItemSensitivity Sensitivity { get; set; }
}
