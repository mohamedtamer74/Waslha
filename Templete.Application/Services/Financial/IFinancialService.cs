namespace Templete.Application.Services;

public interface IFinancialService
{
    Task<ApiResponse<string>?> RecordOrderVisitAsync(
        Order order, DeliveryPaymentProfile delivery, DeliveryAttempt? attempt, int merchantId, bool delivered);
    Task<ApiResponse<string>?> RecordReturnVisitAsync(
        ReturnOrder order, DeliveryPaymentProfile delivery, ReturnOrderAttempt? attempt, int merchantId, decimal originalDeliveryPrice, bool pickedUp);
}
