namespace Templete.Core.Enums;

public enum DeliveryStatus
{
    [DisplayName("Pending", "قيد الانتظار")]
    Pending,

    [DisplayName("Out For Delivery", "جاهز للتوصيل (أُحيل للموصل)")]
    OutForDelivery, // تم تحويله للموصل من قبل الأدمن

    [DisplayName("In Progress", "جاري التوصيل")]
    InProgress, // تم استلامه من قبل الموصل

    [DisplayName("Delivered", "تم التوصيل")]
    Delivered,

    [DisplayName("Returned To Merchant", "مرتجع للتاجر")]
    ReturnedToMerchant, // العميل رفض أو لم يستلم، وتم إرجاع الطلب للتاجر

    [DisplayName("Cancelled", "تم الإلغاء")]
    Cancelled
}
