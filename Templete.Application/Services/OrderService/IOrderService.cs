namespace Templete.Application.Services
{
    public interface IOrderService
    {
        Task<ApiResponse<string>> UpdateOrderStatusAsync(UpdateOrderStatusDto dto, int deliveryId);
        Task<ApiResponse<string>> UpdateReturnOrderStatusAsync(UpdateReturnOrderStatusDto dto, int deliveryId);
        Task<ApiResponse<string>> AssignOrderToDeliveryAsync(AssignDeliveryDto request);
        Task<ApiResponse<string>> AssignOrderToReturnAsync(AssignReturnDto request);
    }
}
