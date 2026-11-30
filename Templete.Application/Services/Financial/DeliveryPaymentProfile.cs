namespace Templete.Application.Services;

/// <summary>
/// بيانات المندوب اللازمة لتسجيل حالة التوصيل وحساب العمولة.
/// </summary>
public sealed record DeliveryPaymentProfile(int Id, DeliveryEarningMethod  ? DeliveryEarningMethod, decimal? DeliveryEarningPerOrder);
