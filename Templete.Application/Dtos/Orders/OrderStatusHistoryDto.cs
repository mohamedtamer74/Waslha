
using Microsoft.OpenApi.Extensions;

namespace Templete.Application.Dtos;

public class OrderStatusHistoryDto : IEntityDto
{
    public int? Id { get; set; }
    public int OrderId { get; set; }
    public int Status { get; set; }
    public string? StatusName { get; set; }

    public DateTime StatusDate { get; set; }

    public int DeliveryId { get; set; } // ID of the delivery person, if applicable
    public string? DeliveryName { get; set; } // Name of the delivery person, if applicable

    public string? Note { get; set; }
    public string? Reason { get; set; }
}
