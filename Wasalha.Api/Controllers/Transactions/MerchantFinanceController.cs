using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Transactions;

[ApiController]
[Authorize(Roles = AppRoles.Merchant)]
[Route("api/merchant/finance")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MerchantFinanceController(IBaseRepository<Wallet> wallets,
    IBaseRepository<Transaction> transactions, IBaseRepository<Settlement> settlements,
    IBaseRepository<Order> orders) : ControllerBase
{
    private const int PageSize = 20;

    [HttpGet]
    public async Task<IActionResult> Get(DateOnly from, DateOnly to, FinanceView view = FinanceView.Ledger,
        int? businessId = null, int page = 1, CancellationToken cancellationToken = default)
    {
        if (User.GetUserId() is not int merchantId) return Unauthorized();
        if (from == default || to < from || !Enum.IsDefined(view) || page < 1 || page > int.MaxValue / PageSize)
            return BadRequest(new { message = "راجع الفترة ونوع العرض ورقم الصفحة." });

        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.ToDateTime(TimeOnly.MaxValue);
        var wallet = await wallets.AsQueryable(row => row.UserId == merchantId).AsNoTracking()
            .Select(row => new { row.Balance, row.BalanceDirection }).SingleOrDefaultAsync(cancellationToken);
        var offset = (page - 1) * PageSize;

        if (view == FinanceView.Sales)
        {
            var sales = orders.AsQueryable(row => row.Business.MerchantId == merchantId
                    && (!businessId.HasValue || row.BusinessId == businessId)
                    && row.DeliveryStatus == DeliveryStatus.Delivered
                    && row.CreateDate >= start && row.CreateDate <= end).AsNoTracking()
                .GroupBy(row => new { row.BusinessId, row.Business.Name })
                .Select(group => new { Id = group.Key.BusinessId, group.Key.Name, OrdersCount = group.Count(),
                    Amount = group.Sum(row => row.OrderFinancial == null ? 0m : row.OrderFinancial.MerchantShare) });
            var count = await sales.CountAsync(cancellationToken);
            var data = await sales.OrderBy(row => row.Name).ThenBy(row => row.Id).Skip(offset).Take(PageSize)
                .ToListAsync(cancellationToken);
            return Ok(new { Wallet = wallet, Data = data, ItemsCount = count, PageIndex = page, PagesCount = PageCount(count) });
        }

        var entries = view == FinanceView.Settlements
            ? settlements.AsQueryable(row => row.UserId == merchantId && row.CreateDate >= start && row.CreateDate <= end)
                .AsNoTracking().Select(row => new FinanceEntry
                {
                    Id = row.Id, Amount = row.TotalAmount, Direction = row.Direction, RecordedAt = row.CreateDate,
                    Note = row.Notes, FromDate = row.FromDate, ToDate = row.ToDate
                })
            : transactions.AsQueryable(row => row.Wallet.UserId == merchantId && row.CreateDate >= start && row.CreateDate <= end)
                .AsNoTracking().Select(row => new FinanceEntry
                {
                    Id = row.Id, Amount = row.Amount, RecordedAt = row.CreateDate, Note = row.Note,
                    Direction = row.Type == TransactionType.Credit ? BalanceDirection.Credit : BalanceDirection.Debit,
                    IsSettled = row.IsSettled, IsSettlementAdjustment = row.IsSettlementAdjustment
                });
        var total = await entries.CountAsync(cancellationToken);
        var movements = await entries.OrderByDescending(row => row.RecordedAt).ThenByDescending(row => row.Id)
            .Skip(offset).Take(PageSize).ToListAsync(cancellationToken);
        return Ok(new { Wallet = wallet, Data = movements, ItemsCount = total, PageIndex = page, PagesCount = PageCount(total) });
    }

    private static int PageCount(int count) => (int)Math.Ceiling(count / (double)PageSize);

    public enum FinanceView { Ledger, Settlements, Sales }

    public sealed class FinanceEntry
    {
        public int Id { get; init; }
        public decimal Amount { get; init; }
        public BalanceDirection Direction { get; init; }
        public DateTime RecordedAt { get; init; }
        public string? Note { get; init; }
        public DateTime? FromDate { get; init; }
        public DateTime? ToDate { get; init; }
        public bool IsSettled { get; init; }
        public bool IsSettlementAdjustment { get; init; }
    }
}
