namespace Templete.Application.Dtos;

public class UpdateReturnOrderStatusDto
{
    public int ReturnOrderId { get; set; }
    public DeliveryAction Action { get; set; }

    //public bool? IsDeliveryPaid { get; set; }
    //public bool? IsRefunded { get; set; } // هل تم رد المبلغ للعميل؟
    //public bool? IsExchangePaid { get; set; } // هل تم دفع مبلغ الاستبدال من العميل؟
}
