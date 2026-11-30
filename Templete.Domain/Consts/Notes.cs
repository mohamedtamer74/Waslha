namespace Templete.Domain.Consts;

public static class Notes
{
    public const string Accepted = "قبِل السائق الأوردر";
    public const string Rejected = "رَفض السائق الأوردر";
    public static class Delivery
    {
        public const string AddedOrder = "تم اضافة الاوردر";
        public const string UpdatedOrder = "تم تعديل الاوردر";
        public const string DeliveryAcceptedTransferredOrder = "السائق وافق على الأوردر المحوَّل له";
        public const string Delivered = "تم تسليم الأوردر";
        public const string NotReceived = "العميل لم يستلم الأوردر";
        public const string AutoAssigned = "تم إسناد الأوردر تلقائيًا للسائق";
    }
    public static class Retry
    {
        public const string RevertedToPendingByMerchantRequest = "تم استرجاع الحالة إلى انتظار لأن التاجر طلب إعادة التوصيل";
        public const string RevertedToPending = "تم استرجاع الحالة إلى انتظار لأن التاجر طلب إعادة التوصيل";
    }
    public static class Return
    {
        public const string ReturnOrderCreated = "تم إنشاء طلب المرتجع، بانتظار إسناده إلى سائق";
        public const string PickedUp = "تم استلام الأوردر";
        public const string NotReceived = "العميل لم يرد";
        public const string ReturnedToMerchant = "تم إرجاع الأوردر للتاجر";
    }

    public static class Payments
    {
        public const string OrderNotPaid = "لم يتم دفع الأوردر";
        public const string OrderPaid = "تم دفع الأوردر";
        public const string DriverCashDelivered = "تم تسليم الكاش من السائق إلى المحاسب";
        public const string AccountantReceived = "تم استلام فلوس الأوردر من السائق";

        public const string ReturnDeliveryNotPaid = "لم يتم دفع مصاريف التوصيل";
        public const string ReturnRefunded = "تم رد المبلغ للعميل";
        public const string ReturnExchangePaid = "تم دفع مبلغ الاستبدال";
        public const string OrderPaidDeliveryNotPaid = "تم دفع الأوردر ولكن لم يتم دفع مصاريف التوصيل";
    }


    public static class Admin
    {
        public static string AssignedManually(string deliveryName) =>
            $"تم الإسناد يدويًا بواسطة  الأدمن إلى السائق: {deliveryName}";
    }
}
