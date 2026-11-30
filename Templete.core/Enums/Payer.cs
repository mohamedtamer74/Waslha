namespace Templete.Core.Enums;

public enum Payer
{
    [DisplayName("Free", "مجانية")]
    Free, // المحاولة مجانية

    [DisplayName("Merchant", "على حساب التاجر")]
    Merchant, // التاجر هو اللي هيدفع تكلفة المحاولة

    [DisplayName("Customer", "على حساب العميل")]
    Customer // العميل هو اللي هيدفع
}