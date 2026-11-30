namespace Templete.Application.Dtos;

public class UpdateOrderStatusDto
{
    public int OrderId { get; set; }
    public DeliveryAction Action { get; set; }

    //public bool? IsOrderPaid { get; set; }
    //public bool? IsDeliveryPaid { get; set; }
}
