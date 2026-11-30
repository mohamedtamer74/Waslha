namespace Templete.Application.Services;

public interface IOrderStatusService
{
    Task<ApiResponse<string>> HandleDeliveryActionAsync(
        Order order, UpdateOrderStatusDto dto, DeliveryPaymentProfile delivery, int merchantId);
    Task<ApiResponse<string>> HandleReturnActionAsync(
        ReturnOrder returnOrder, UpdateReturnOrderStatusDto dto, DeliveryPaymentProfile delivery, int merchantId, decimal originalDeliveryPrice);
}
