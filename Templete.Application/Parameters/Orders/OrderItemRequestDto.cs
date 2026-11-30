namespace Templete.Application.Parameters;

public class OrderItemRequestDto
{
    public string ItemType { get; set; } = null!;
    public int Quantity { get; set; }
    public ItemSensitivity Sensitivity { get; set; }
}
