namespace Templete.Core.Enums;

public enum DeliveryAction
{
    [DisplayName("Accept", "قبول")]
    Accept,

    [DisplayName("Reject", "رفض")]
    Reject,

    [DisplayName("Delivered", "تم التوصيل")]
    Delivered,

    [DisplayName("Customer Did Not Receive", "العميل لم يستلم")]
    CustomerDidNotReceive,

    [DisplayName("Returned to Merchant", "تم ارجاع الطلب للتاجر")]
    OrderReturnedToMerchant,
}
