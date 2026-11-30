using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Transactions;

[ApiController]
[Authorize(Roles = AppRoles.Delivery)]
[Route("api/courier/finance")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CourierFinanceController(
    IBaseRepository<DeliveryShare> shares,
    IBaseRepository<DeliveryCashCollection> collections,
    IBaseRepository<Wallet> wallets,
    IBaseRepository<Settlement> settlements) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not int courierId) return Unauthorized();

        if (from.HasValue != to.HasValue || from > to)
            return BadRequest(new { message = "اختار تاريخ بداية ونهاية صحيحين." });

        var start = from?.ToDateTime(TimeOnly.MinValue);
        var end = to?.ToDateTime(TimeOnly.MaxValue);
        var earnings = await shares.AsQueryable(row => row.DeliveryId == courierId
                && (start == null || (row.CreateDate >= start && row.CreateDate <= end))).AsNoTracking()
            .GroupBy(row => row.IsPaidToDelivery)
            .Select(group => new { Posted = group.Key, Amount = group.Sum(row => row.Amount) })
            .ToListAsync(cancellationToken);
        var cash = await collections.AsQueryable(row => row.DeliveryId == courierId
                && row.Kind != DeliveryCashKind.Earning
                && (start == null || (row.CollectionDate >= start && row.CollectionDate <= end)))
            .AsNoTracking()
            .Select(row => new
            {
                row.Kind,
                row.AmountCollected,
                Settled = row.IsSettled || row.SettlementId != null,
                HandoverReported = row.Kind == DeliveryCashKind.CustomerCash &&
                    ((row.Order != null && row.Order.OrderFinancial.IsDriverCashDelivered)
                    || (row.ReturnOrder != null && row.ReturnOrder.ReturnOrderFinancial.IsDriverCashDelivered))
            })
            .GroupBy(row => new { row.Kind, row.Settled, row.HandoverReported })
            .Select(group => new { group.Key.Kind, group.Key.Settled, group.Key.HandoverReported,
                Amount = group.Sum(row => row.AmountCollected) })
            .ToListAsync(cancellationToken);
        var wallet = start.HasValue ? null : await wallets.AsQueryable(row => row.UserId == courierId).AsNoTracking()
            .Select(row => new { row.Balance, row.BalanceDirection }).SingleOrDefaultAsync(cancellationToken);
        var settledToCourier = await settlements.AsQueryable(row => row.UserId == courierId && row.Direction == BalanceDirection.Credit
                && (start == null || (row.CreateDate >= start && row.CreateDate <= end)))
            .AsNoTracking().SumAsync(row => row.TotalAmount, cancellationToken);

        var customerCash = cash.Where(row => row.Kind == DeliveryCashKind.CustomerCash).ToList();
        return Ok(new
        {
            Earned = earnings.Sum(row => row.Amount),
            PostedEarnings = earnings.Where(row => row.Posted).Sum(row => row.Amount),
            PendingEarnings = earnings.Where(row => !row.Posted).Sum(row => row.Amount),
            SettledToCourier = settledToCourier,
            WalletBalance = wallet?.Balance,
            WalletDirection = wallet?.BalanceDirection,
            CashCollected = customerCash.Sum(row => row.Amount),
            CashConfirmed = customerCash.Where(row => row.Settled).Sum(row => row.Amount),
            CashToHandOver = customerCash.Where(row => !row.Settled && !row.HandoverReported).Sum(row => row.Amount),
            CashAwaitingConfirmation = customerCash.Where(row => !row.Settled && row.HandoverReported).Sum(row => row.Amount),
            PendingRefundReimbursement = cash.Where(row => !row.Settled && row.Kind == DeliveryCashKind.CustomerRefund).Sum(row => row.Amount)
        });
    }
}
