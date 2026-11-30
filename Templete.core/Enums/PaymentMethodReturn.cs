namespace Templete.Core.Enums;

public enum PaymentMethodReturn
{
    [DisplayName("Cash By Delivery", "استرداد نقدي عن طريق المندوب")]
    CashByDelivery,

    [DisplayName("Refund Not Handled By Us", "تم خارج النظام")]
    RefundNotHandledByUs
}
