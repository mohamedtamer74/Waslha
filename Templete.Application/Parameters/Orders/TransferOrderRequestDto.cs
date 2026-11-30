namespace Templete.Application.Parameters;

public class TransferOrderRequestDto
{
    public int OrderId { get; set; }
    public int ToDeliveryId { get; set; }
    public string? Reason { get; set; }
    public int ExpectedDeliveryId { get; set; }
    public DeliveryStatus ExpectedStatus { get; set; }
    public bool HandoffConfirmed { get; set; }
}
