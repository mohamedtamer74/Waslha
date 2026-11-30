using Templete.Domain.Consts;

namespace Templete.Application.Services;

public class OrderStatusService(
    IStringLocalizer<OrderStatusService> localization,
    IFinancialService financialService) : IOrderStatusService
{
    public async Task<ApiResponse<string>> HandleDeliveryActionAsync(
        Order order, UpdateOrderStatusDto dto, DeliveryPaymentProfile delivery, int merchantId)
    {
        var attempt = order.DeliveryAttempts.MaxBy(item => item.AttemptNumber);

        switch (dto.Action)
        {
            case DeliveryAction.Accept:
                if (order.DeliveryStatus != DeliveryStatus.OutForDelivery)
                    return Error(JsonKey.CannotAcceptOrder);

                order.DeliveryStatus = DeliveryStatus.InProgress;
                AddHistory(order, delivery.Id, Notes.Accepted);
                return Success(JsonKey.OrderAcceptedByDeliveryPerson);

            case DeliveryAction.Reject:
                if (order.DeliveryStatus != DeliveryStatus.OutForDelivery)
                    return Error(JsonKey.CannotRejectOrder);

                order.DeliveryStatus = DeliveryStatus.Pending;
                order.DeliveryId = null;
                if (attempt is null)
                    order.OriginalDeliveryId = null;
                AddHistory(order, null, Notes.Rejected);
                return Success(JsonKey.OrderRejectedByDeliveryPerson);

            case DeliveryAction.Delivered:
            case DeliveryAction.CustomerDidNotReceive:
            case DeliveryAction.OrderReturnedToMerchant:
                var (status, failure, note, success) = dto.Action switch
                {
                    DeliveryAction.Delivered => (DeliveryStatus.Delivered, JsonKey.CannotMarkAsDelivered,
                        Notes.Delivery.Delivered, JsonKey.OrderDeliveredSuccessfully),
                    DeliveryAction.CustomerDidNotReceive => (DeliveryStatus.Cancelled, JsonKey.CannotMarkAsCustomerDidNotReceive,
                        Notes.Delivery.NotReceived, JsonKey.OrderNotReceivedByCustomer),
                    _ => (DeliveryStatus.ReturnedToMerchant, JsonKey.CannotReturnOrderToMerchant,
                        Notes.Return.ReturnedToMerchant, JsonKey.OrderReturnedToMerchant)
                };

                if (order.DeliveryStatus != DeliveryStatus.InProgress)
                    return Error(failure);

                // تتغير الحالة بعد نجاح تسجيل كل القيود، ويُحفظ الكل معاً.
                var error = await financialService.RecordOrderVisitAsync(order, delivery, attempt, merchantId, status == DeliveryStatus.Delivered);
                if (error is not null)
                    return error;

                order.DeliveryStatus = status;
                if (status == DeliveryStatus.ReturnedToMerchant)
                    order.DeliveryId = null;
                AddHistory(order, delivery.Id, note);
                return Success(success);

            default:
                return Error(JsonKey.UnknownDeliveryAction);
        }
    }

    public async Task<ApiResponse<string>> HandleReturnActionAsync(
        ReturnOrder order, UpdateReturnOrderStatusDto dto, DeliveryPaymentProfile delivery, int merchantId, decimal originalDeliveryPrice)
    {
        var attempt = order.ReturnAttempts.MaxBy(item => item.AttemptNumber);

        switch (dto.Action)
        {
            case DeliveryAction.Accept:
                if (order.DeliveryStatus != ReturnDeliveryStatus.OutForDelivery)
                    return Error(JsonKey.CannotAcceptOrder);

                order.DeliveryStatus = ReturnDeliveryStatus.PickupInProgress;
                AddHistory(order, delivery.Id, Notes.Accepted);
                return Success(JsonKey.OrderAcceptedByDeliveryPerson);

            case DeliveryAction.Reject:
                if (order.DeliveryStatus != ReturnDeliveryStatus.OutForDelivery)
                    return Error(JsonKey.CannotRejectOrder);

                order.DeliveryStatus = ReturnDeliveryStatus.Pending;
                order.DeliveryId = null;
                if (attempt is null)
                    order.OriginalDeliveryId = null;
                AddHistory(order, delivery.Id, Notes.Rejected);
                return Success(JsonKey.OrderRejectedByDeliveryPerson);

            case DeliveryAction.Delivered:
            case DeliveryAction.CustomerDidNotReceive:
                var pickedUp = dto.Action == DeliveryAction.Delivered;
                if (order.DeliveryStatus != ReturnDeliveryStatus.PickupInProgress)
                    return Error(pickedUp ? JsonKey.CannotMarkAsDelivered : JsonKey.CannotMarkAsCustomerDidNotReceive);

                var error = await financialService.RecordReturnVisitAsync(order, delivery, attempt, merchantId, originalDeliveryPrice, pickedUp);
                if (error is not null)
                    return error;

                order.DeliveryStatus = pickedUp ? ReturnDeliveryStatus.PickedUp : ReturnDeliveryStatus.Cancelled;
                AddHistory(order, delivery.Id, pickedUp ? Notes.Return.PickedUp : Notes.Return.NotReceived);
                return Success(pickedUp ? JsonKey.OrderDeliveredSuccessfully : JsonKey.OrderNotReceivedByCustomer);

            default:
                return Error(JsonKey.UnknownDeliveryAction);
        }
    }

    private ApiResponse<string> Error(string key) => new(localization[key], false, 400);

    private ApiResponse<string> Success(string key) => new(localization[key], true, 200);

    private static void AddHistory(Order order, int? deliveryId, string note) =>
        order.StatusHistory.Add(new OrderStatusHistory { DeliveryId = deliveryId, Status = order.DeliveryStatus, Note = note });

    private static void AddHistory(ReturnOrder order, int deliveryId, string note) =>
        order.StatusHistory.Add(new ReturnOrderStatusHistory { DeliveryId = deliveryId, Status = order.DeliveryStatus, Notes = note });
}
