using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Orders;

[Authorize(Roles = AppRoles.Admin)]
public class TransferOrdersController(
    IServiceProvider serviceProvider,
    IStringLocalizer<TransferOrder> localization,
    IBaseRepository<Order> orders,
    IBaseRepository<User> users)
    : BaseApiController<TransferOrder, TransferOrderDto, TransferOrderRequestDto>(serviceProvider, localization)
{
    [HttpGet("[action]/{orderId:int}")]
    public async Task<IActionResult> GetEligibleCouriers(int orderId)
    {
        var order = await orders.AsQueryable(row => row.Id == orderId).AsNoTracking()
            .Select(row => new { row.AreaId, row.DeliveryId, row.DeliveryStatus, DeliveryName = row.Delivery!.Name }).SingleOrDefaultAsync();
        if (order is null)
            return NotFound();
        if (order.DeliveryId is null || !CanTransfer(order.DeliveryStatus))
            return Conflict(new { message = "الطلب غير متاح للنقل في حالته الحالية." });

        var couriers = await EligibleCouriers(order.AreaId, order.DeliveryId.Value)
            .OrderBy(user => user.Name).ThenBy(user => user.Id)
            .Select(user => new { user.Id, user.Name }).ToListAsync();
        return Ok(new { order.DeliveryStatus, order.DeliveryId, order.DeliveryName, Couriers = couriers });
    }

    public override async Task<IActionResult> Add([FromBody] TransferOrderRequestDto request)
    {
        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > 500)
            return BadRequest(new { message = "اكتب سبب النقل في حدود ٥٠٠ حرف." });

        var order = await orders.AsQueryable(row => row.Id == request.OrderId)
            .Include(row => row.DeliveryAttempts.OrderByDescending(attempt => attempt.AttemptNumber).Take(1))
            .SingleOrDefaultAsync();
        if (order is null)
            return NotFound();
        if (order.DeliveryId is not int fromId || !CanTransfer(order.DeliveryStatus)
            || fromId != request.ExpectedDeliveryId || order.DeliveryStatus != request.ExpectedStatus)
            return Conflict(new { message = "تغيّر المندوب أو حالة الطلب. افتح تفاصيل الطلب من جديد." });

        var handedOver = order.DeliveryStatus == DeliveryStatus.InProgress;
        if (handedOver && !request.HandoffConfirmed)
            return BadRequest(new { message = "أكد تسليم الشحنة فعليًا للمندوب الجديد قبل النقل." });

        var target = await EligibleCouriers(order.AreaId, fromId).Where(user => user.Id == request.ToDeliveryId)
            .Select(user => new { user.Id, user.Name }).SingleOrDefaultAsync();
        if (target is null)
            return BadRequest(new { message = "اختر مندوبًا بديلًا يغطي منطقة الطلب." });

        var fromName = await users.AsQueryable(user => user.Id == fromId).AsNoTracking()
            .Select(user => user.Name).SingleOrDefaultAsync();
        var receivedDate = handedOver ? DateTime.Now : (DateTime?)null;
        var transfer = new TransferOrder
        {
            OrderId = order.Id, FromDeliveryId = fromId, ToDeliveryId = target.Id,
            Status = TransferStatus.Approved, Reason = reason, ReceivedDate = receivedDate,
            TransferHistories = [new OrderTransferHistory
            {
                OrderId = order.Id, FromDeliveryId = fromId, ToDeliveryId = target.Id,
                Status = TransferStatus.Approved, Reason = reason, ReceivedDate = receivedDate
            }]
        };

        order.DeliveryId = target.Id;
        var attempt = order.DeliveryAttempts.MaxBy(row => row.AttemptNumber);
        if (attempt is not null)
            attempt.DeliveryId = target.Id;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Status = order.DeliveryStatus, DeliveryId = target.Id, Reason = reason,
            Note = $"تم نقل الطلب من {fromName ?? fromId.ToString()} إلى {target.Name}."
                + (handedOver ? " أكد الأدمن تسليم الشحنة للمندوب الجديد." : "")
        });

        await _baseRepository.AddAsync(transfer);
        try
        {
            await _unitOfWork.Complete();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "تغيّر الطلب أثناء النقل. حدّث البيانات وحاول مرة أخرى." });
        }

        return Ok(new ApiResponse<string>("تم نقل الطلب.", true, 200));
    }

    public override Task<IActionResult> Update(int id, [FromBody] TransferOrderRequestDto updateDto) =>
        Task.FromResult<IActionResult>(StatusCode(405));

    public override Task<IActionResult> Delete(int id) =>
        Task.FromResult<IActionResult>(StatusCode(405));

    private static bool CanTransfer(DeliveryStatus status) =>
        status is DeliveryStatus.OutForDelivery or DeliveryStatus.InProgress;

    private IQueryable<User> EligibleCouriers(int areaId, int fromId) =>
        users.AsQueryable(user => user.Id != fromId
            && user.UserRoles.Any(role => role.Role.Name == AppRoles.Delivery)
            && user.DeliveryAreaAssignments.Any(link => link.AreaId == areaId)).AsNoTracking();
}
