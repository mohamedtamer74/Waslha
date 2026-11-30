namespace Templete.Application.Dtos;

public sealed class OrderTrackingDto : IEntityDto
{
    public int? Id { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string AreaName { get; set; } = string.Empty;
    public string? DeliveryName { get; set; }
    public DeliveryStatus DeliveryStatus { get; set; }
    public DateTime ScheduledDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed record OrderTrackingEvent(int Id, DateTime Date, int Status, string? Note,
    string? Reason, string? Actor, string? Courier, int? ReturnId = null);

public sealed record OrderTrackingAttempt(int Id, int Number, DateTime Date, string? Courier,
    string? Reason, bool IsFree, int? ReturnId = null);
