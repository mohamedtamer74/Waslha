namespace Templete.Application.Dtos;

public class ReturnOrderDto : IEntityDto
{
    public int? Id { get; set; }
    public int OrderId { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string AreaName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public DateTime ScheduledDeliveryDate { get; set; }
    public DateTime CreateDate { get; set; }
    public ReturnDeliveryStatus DeliveryStatus { get; set; }
    public OrderReturnStatus ReturnStatus { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal ExchangeAmount { get; set; }
    public decimal DeliveryPrice { get; set; }
    public PaymentMethodReturn PaymentMethod { get; set; }
    public Payer Payer { get; set; }
    public string? Reason { get; set; }
    public bool HasCustomerCash { get; set; }
    public bool IsDriverCashDelivered { get; set; }
}
