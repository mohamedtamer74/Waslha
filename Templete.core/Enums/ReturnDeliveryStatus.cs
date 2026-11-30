namespace Templete.Core.Enums;

public enum ReturnDeliveryStatus
{
    [DisplayName("Pending", "قيد الانتظار")]
    Pending, // لسه ما بدأش

    [DisplayName("Out For Delivery", "جاهز للتوصيل (أُحيل للموصل)")]
    OutForDelivery, // تم تحويله للموصل من قبل الأدمن

    [DisplayName("Pickup In Progress", "جاري الاستلام من العميل")]
    PickupInProgress, // الموصل رايح ياخد الحاجة

    [DisplayName("Picked Up", "تم الاستلام من العميل")]
    PickedUp, // الموصل استلم الحاجة

    [DisplayName("Cancelled", "تم الإلغاء")]
    Cancelled
}
