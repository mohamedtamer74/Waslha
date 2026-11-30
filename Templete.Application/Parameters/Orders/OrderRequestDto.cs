namespace Templete.Application.Parameters;

public class OrderRequestDto
{
    public int BusinessId { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    public int AreaId { get; set; }

    public decimal OrderPrice { get; set; }      // بيدخله التاجر

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime ScheduledDeliveryDate { get; set; }
    public List<OrderItemRequestDto> Items { get; set; } = [];
}
