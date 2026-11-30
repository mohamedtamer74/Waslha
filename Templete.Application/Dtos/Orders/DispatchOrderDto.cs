namespace Templete.Application.Dtos;

public sealed class DispatchOrderDto : IEntityDto
{
    public int? Id { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string AreaName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime ScheduledDeliveryDate { get; set; }
}
