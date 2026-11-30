using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Orders;

[ApiController]
[Route("api/workspace-overview")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class WorkspaceOverviewController(IBaseRepository<Business> businesses,
    IBaseRepository<Order> orders, IBaseRepository<ReturnOrder> returns,
    IBaseRepository<DeliveryCashCollection> cash, IBaseRepository<DeliveryShare> shares,
    IBaseRepository<OrderStatusHistory> history, IStringLocalizer<WorkspaceOverviewController> localizer) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = OrderBusinessAccess.Readers)]
    public async Task<IActionResult> Get(int? businessId, CancellationToken cancellationToken)
    {
        var scope = businesses.AsQueryable().ForAccount(User, includeAdmin: true).AsNoTracking();
        var available = await scope.OrderBy(row => row.Name).ThenBy(row => row.Id)
            .Select(row => new { row.Id, row.Name }).ToListAsync(cancellationToken);
        if (businessId.HasValue && !available.Any(row => row.Id == businessId))
            return NotFound(new { message = localizer["Workspace.BusinessUnavailable"].Value });

        if (businessId.HasValue) scope = scope.Where(row => row.Id == businessId);
        var ids = scope.Select(row => row.Id);
        var scopedOrders = orders.AsQueryable(row => ids.Contains(row.BusinessId)).AsNoTracking();
        var orderCounts = await scopedOrders.GroupBy(row => row.DeliveryStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(cancellationToken);
        var returnCounts = await returns.AsQueryable(row => ids.Contains(row.Order.BusinessId)).AsNoTracking()
            .GroupBy(row => row.DeliveryStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(cancellationToken);
        var recentOrders = await scopedOrders.OrderByDescending(row => row.CreateDate).ThenByDescending(row => row.Id)
            .Take(8).Select(row => new
            {
                row.Id, BusinessName = row.Business.Name, row.CustomerName,
                Status = row.DeliveryStatus, CreatedAt = row.CreateDate
            }).ToListAsync(cancellationToken);

        return Ok(new
        {
            Businesses = available,
            TotalOrders = orderCounts.Sum(row => row.Count),
            PendingOrders = orderCounts.Where(row => row.Status == DeliveryStatus.Pending).Sum(row => row.Count),
            ActiveOrders = orderCounts.Where(row => row.Status is DeliveryStatus.OutForDelivery or DeliveryStatus.InProgress)
                .Sum(row => row.Count),
            DeliveredOrders = orderCounts.Where(row => row.Status == DeliveryStatus.Delivered).Sum(row => row.Count),
            TotalReturns = returnCounts.Sum(row => row.Count),
            OpenReturns = returnCounts.Where(row => row.Status is ReturnDeliveryStatus.Pending
                or ReturnDeliveryStatus.OutForDelivery or ReturnDeliveryStatus.PickupInProgress).Sum(row => row.Count),
            RecentOrders = recentOrders
        });
    }

    [HttpGet("accounting")]
    [Authorize(Roles = AppRoles.Accountant + "," + AppRoles.Admin)]
    public async Task<IActionResult> Accounting(CancellationToken cancellationToken)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var sales = await orders.AsQueryable(row => row.DeliveryStatus == DeliveryStatus.Delivered
                && row.OrderFinancial != null && row.StatusHistory.Any(entry =>
                    entry.Status == DeliveryStatus.Delivered && entry.CreateDate >= today && entry.CreateDate < tomorrow))
            .AsNoTracking().SumAsync(row => row.OrderFinancial.MerchantShare, cancellationToken);
        var customerCash = cash.AsQueryable(row => row.Kind == DeliveryCashKind.CustomerCash).AsNoTracking();
        var totals = await customerCash.Where(row => row.CollectionDate >= today || (!row.IsSettled && row.SettlementId == null))
            .GroupBy(_ => 1).Select(group => new
            {
                CollectedToday = group.Sum(row => row.CollectionDate >= today && row.CollectionDate < tomorrow ? row.AmountCollected : 0m),
                PendingCash = group.Sum(row => !row.IsSettled && row.SettlementId == null ? row.AmountCollected : 0m)
            }).FirstOrDefaultAsync(cancellationToken);
        return Ok(new { SalesToday = sales, CashToday = totals?.CollectedToday ?? 0m, OpenCash = totals?.PendingCash ?? 0m });
    }

    [HttpGet("courier")]
    [Authorize(Roles = AppRoles.Delivery)]
    public async Task<IActionResult> Courier(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not int courierId) return Unauthorized();
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var activeOrders = await orders.AsQueryable(row => row.DeliveryId == courierId &&
            (row.DeliveryStatus == DeliveryStatus.OutForDelivery || row.DeliveryStatus == DeliveryStatus.InProgress))
            .CountAsync(cancellationToken);
        var openReturns = await returns.AsQueryable(row => row.DeliveryId == courierId &&
            (row.DeliveryStatus == ReturnDeliveryStatus.OutForDelivery || row.DeliveryStatus == ReturnDeliveryStatus.PickupInProgress))
            .CountAsync(cancellationToken);
        var deliveredToday = await history.AsQueryable(row => row.DeliveryId == courierId
                && row.Status == DeliveryStatus.Delivered && row.CreateDate >= today && row.CreateDate < tomorrow)
            .Select(row => row.OrderId).Distinct().CountAsync(cancellationToken);
        var earnedToday = await shares.AsQueryable(row => row.DeliveryId == courierId
                && row.CreateDate >= today && row.CreateDate < tomorrow)
            .AsNoTracking().SumAsync(row => row.Amount, cancellationToken);
        var openCash = await cash.AsQueryable(row => row.DeliveryId == courierId
                && row.Kind == DeliveryCashKind.CustomerCash && !row.IsSettled && row.SettlementId == null)
            .AsNoTracking().SumAsync(row => row.AmountCollected, cancellationToken);
        return Ok(new { ActiveOrders = activeOrders, OpenReturns = openReturns, DeliveredToday = deliveredToday,
            EarnedToday = earnedToday, OpenCash = openCash });
    }
}
