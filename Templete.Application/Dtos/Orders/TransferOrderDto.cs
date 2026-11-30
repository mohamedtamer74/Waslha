namespace Templete.Application.Dtos;

public class TransferOrderDto : IEntityDto
{
    public int? Id { get; set; }
    public int OrderId { get; set; }
    public int FromDeliveryId { get; set; }
    public string FromDeliveryName { get; set; } = string.Empty;
    public int ToDeliveryId { get; set; }
    public string ToDeliveryName { get; set; } = string.Empty;

    public TransferStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;

    public DateTime? ReceivedDate { get; set; }
    public string? Reason { get; set; }
}
