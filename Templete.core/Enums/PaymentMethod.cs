namespace Templete.Core.Enums;

public enum PaymentMethod
{
    [DisplayName("Online", "دفع إلكتروني")]
    Online,

    [DisplayName("Cash Total To Delivery", "الدفع كاش بالكامل للمندوب")]
    CashTotalToDelivery,

    [DisplayName("Delivery Price Only", "الدفع كاش لمصاريف التوصيل فقط")]
    DeliveryPriceOnly
}
