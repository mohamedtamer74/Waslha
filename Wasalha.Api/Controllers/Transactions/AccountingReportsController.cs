using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Transactions;

[ApiController]
[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
[Route("api/accounting/reports")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountingReportsController(IBaseRepository<DeliveryCashCollection> cash,
    IBaseRepository<Settlement> settlements) : ControllerBase
{
    private const int PageSize = 20;

    [HttpGet]
    public async Task<IActionResult> Get(DateOnly from, DateOnly to, bool isSettlement = false, int? accountId = null,
        bool? merchants = null, int? status = null, int page = 1, CancellationToken cancellationToken = default)
    {
        if (from == default || to < from || page < 1 || page > int.MaxValue / PageSize || status is < 0 or > 2)
            return BadRequest(new { message = "راجع الفترة والحالة ورقم الصفحة." });

        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.ToDateTime(TimeOnly.MaxValue);
        IQueryable<ReportRow> rows;
        if (isSettlement)
        {
            var query = settlements.AsQueryable(row => row.CreateDate >= start && row.CreateDate <= end
                && (!accountId.HasValue || row.UserId == accountId)).AsNoTracking();
            if (merchants.HasValue)
            {
                var role = merchants.Value ? AppRoles.Merchant : AppRoles.Delivery;
                query = query.Where(row => row.User.UserRoles.Any(link => link.Role.Name == role));
            }
            rows = query.Select(row => new ReportRow
            {
                Id = row.Id, AccountName = row.User.Name, Amount = row.TotalAmount,
                Status = (int)row.Direction, RecordedAt = row.CreateDate
            });
        }
        else
        {
            rows = cash.AsQueryable(row => row.Kind == DeliveryCashKind.CustomerCash
                    && row.CollectionDate >= start && row.CollectionDate <= end
                    && (!accountId.HasValue || row.DeliveryId == accountId)).AsNoTracking()
                .Select(row => new ReportRow
                {
                    Id = row.Id, AccountName = row.Delivery.Name, Amount = row.AmountCollected,
                    RecordedAt = row.CollectionDate, OrderId = row.OrderId, ReturnId = row.ReturnOrderId,
                    Status = row.IsSettled || row.SettlementId != null ? 2 :
                        (row.Order != null && row.Order.OrderFinancial.IsDriverCashDelivered)
                        || (row.ReturnOrder != null && row.ReturnOrder.ReturnOrderFinancial.IsDriverCashDelivered) ? 1 : 0
                });
        }

        var totals = await rows.GroupBy(row => row.Status)
            .Select(group => new { Status = group.Key, Amount = group.Sum(row => row.Amount), Count = group.Count() })
            .OrderBy(group => group.Status).ToListAsync(cancellationToken);
        var count = totals.Where(row => !status.HasValue || row.Status == status).Sum(row => row.Count);
        if (status.HasValue) rows = rows.Where(row => row.Status == status);
        var data = await rows.OrderByDescending(row => row.RecordedAt).ThenByDescending(row => row.Id)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
        return Ok(new { Data = data, Totals = totals, ItemsCount = count, PageIndex = page,
            PagesCount = (int)Math.Ceiling(count / (double)PageSize) });
    }

    public sealed class ReportRow
    {
        public int Id { get; init; }
        public string AccountName { get; init; } = "";
        public decimal Amount { get; init; }
        public int Status { get; init; }
        public DateTime RecordedAt { get; init; }
        public int? OrderId { get; init; }
        public int? ReturnId { get; init; }
    }
}
