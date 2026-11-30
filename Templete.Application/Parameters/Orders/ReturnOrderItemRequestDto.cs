namespace Templete.Application.Parameters;

public class ReturnOrderItemRequestDto
{
    public string ItemType { get; set; } = null!;
    public int QuantityReturned { get; set; }
    public ItemSensitivity Sensitivity { get; set; }
}
