namespace Templete.Application.Services;

public class SettlementService(
    IBaseRepository<Settlement> settlements,
    IBaseRepository<DeliveryCashCollection> collections,
    IBaseRepository<Transaction> transactions,
    IBaseRepository<Wallet> wallets,
    IBaseRepository<User> users,
    IUnitOfWork unitOfWork,
    IStringLocalizer<Settlement> localization)
{
    public async Task<ApiResponse<string>> SettleDeliveryEarningsAsync(int userId, DateTime from, DateTime to, string? notes,
        int? expectedCount = null, decimal? expectedTotal = null, BalanceDirection? expectedDirection = null)
    {
        var error = await ValidateAsync(userId, from, to);
        if (error is not null)
            return error;

        var entries = await OpenEarnings(userId, from, to).Include(entry => entry.DeliveryShare).ToListAsync();

        if (entries.Count == 0)
            return NoData();

        var total = entries.Sum(entry => entry.AmountCollected);
        if (PreviewChanged(expectedCount, expectedTotal, expectedDirection, entries.Count, total)) return Changed();

        var settlement = new Settlement
        {
            UserId = userId,
            FromDate = from,
            ToDate = to,
            Notes = notes,
            TotalAmount = Math.Abs(total),
            Direction = BalanceDirections.FromSigned(total),
            DeliveryCashCollections = entries
        };

        foreach (var entry in entries)
        {
            entry.IsSettled = true;
            if (entry.DeliveryShare is not null)
                entry.DeliveryShare.IsPaidToDelivery = true;
        }

        return await SaveAsync(settlement);
    }

    public async Task<ApiResponse<string>> SettleWalletAsync(int userId, DateTime from, DateTime to, string? notes,
        int? expectedCount = null, decimal? expectedTotal = null, BalanceDirection? expectedDirection = null)
    {
        var error = await ValidateAsync(userId, from, to);
        if (error is not null)
            return error;

        var wallet = await wallets.GetAsync(wallet => wallet.UserId == userId);
        if (wallet is null)
            return NoData();

        var entries = await OpenWalletEntries(userId, from, to).ToListAsync();

        if (entries.Count == 0)
            return NoData();

        var total = entries.Sum(entry => entry.Type == TransactionType.Debit ? -entry.Amount : entry.Amount);
        if (PreviewChanged(expectedCount, expectedTotal, expectedDirection, entries.Count, total)) return Changed();
        var settlement = new Settlement
        {
            UserId = userId,
            FromDate = from,
            ToDate = to,
            Notes = notes,
            TotalAmount = Math.Abs(total),
            Direction = BalanceDirections.FromSigned(total),
            Transactions = entries
        };

        foreach (var entry in entries)
            entry.IsSettled = true;

        // قيد التسوية يعكس صافي الحركات حتى يظل الرصيد مطابقاً لدفتر المحفظة.
        if (total != 0m)
        {
            var type = total > 0m ? TransactionType.Debit : TransactionType.Credit;
            var offset = wallet.Post(type, Math.Abs(total), $"تسوية محفظة للفترة من {from:yyyy-MM-dd} إلى {to:yyyy-MM-dd}");
            offset.IsSettled = true;
            offset.IsSettlementAdjustment = true;
            settlement.Transactions.Add(offset);
        }

        return await SaveAsync(settlement);
    }

    public async Task<ApiResponse<SettlementPreviewDto>> PreviewAsync(int userId, DateTime from, DateTime to, bool wallet)
    {
        var error = await ValidateAsync(userId, from, to);
        if (error is not null) return new(error.Message, false, error.StatusCode);

        var lines = wallet
            ? OpenWalletEntries(userId, from, to).Select(entry => new
            {
                Kind = entry.Type == TransactionType.Debit ? "walletDebit" : "walletCredit",
                Amount = entry.Type == TransactionType.Debit ? -entry.Amount : entry.Amount
            })
            : OpenEarnings(userId, from, to).Select(entry => new
            {
                Kind = entry.Kind == DeliveryCashKind.CustomerRefund ? "refundReimbursement" :
                    entry.ReturnOrderId != null ? "returnEarning" : "orderEarning",
                Amount = entry.AmountCollected
            });
        var groups = await lines.GroupBy(entry => entry.Kind)
            .Select(group => new { Kind = group.Key, Count = group.Count(), Amount = group.Sum(entry => entry.Amount) })
            .ToListAsync();
        var total = groups.Sum(group => group.Amount);
        return new(new SettlementPreviewDto(groups.Sum(group => group.Count), Math.Abs(total),
            BalanceDirections.FromSigned(total),
            groups.Select(group => new SettlementPreviewLine(group.Kind, Math.Abs(group.Amount))).ToArray()));
    }

    private IQueryable<DeliveryCashCollection> OpenEarnings(int userId, DateTime from, DateTime to)
    {
        var start = from.Date;
        var end = EndOfDay(to);
        return collections.AsQueryable(entry => entry.DeliveryId == userId && entry.Kind != DeliveryCashKind.CustomerCash
            && !entry.IsSettled && entry.SettlementId == null && entry.CollectionDate >= start && entry.CollectionDate <= end);
    }

    private IQueryable<Transaction> OpenWalletEntries(int userId, DateTime from, DateTime to)
    {
        var start = from.Date;
        var end = EndOfDay(to);
        return transactions.AsQueryable(entry => entry.Wallet.UserId == userId && !entry.IsSettled
            && entry.SettlementId == null && entry.CreateDate >= start && entry.CreateDate <= end);
    }

    private static bool PreviewChanged(int? count, decimal? total, BalanceDirection? direction, int currentCount, decimal currentTotal) =>
        (count.HasValue && count.Value != currentCount)
        || (direction.HasValue && direction != BalanceDirections.FromSigned(currentTotal))
        || (total.HasValue && total.Value != (direction.HasValue ? Math.Abs(currentTotal) : currentTotal));

    private static ApiResponse<string> Changed() => new("الحركات اتغيّرت منذ المعاينة. اعرض التسوية من جديد.", false, 409);

    /// <summary>
    /// يربط النقد المستلم من العميل بتسوية عند تسليمه للمحاسب، ضمن نفس حفظ حالة الطلب.
    /// </summary>
    public async Task StageDriverCashHandoverAsync(int deliveryId, int? orderId, int? returnOrderId)
    {
        var entries = await collections.AsQueryable(entry => entry.DeliveryId == deliveryId &&
                entry.OrderId == orderId && entry.ReturnOrderId == returnOrderId &&
                entry.Kind == DeliveryCashKind.CustomerCash && !entry.IsSettled && entry.SettlementId == null)
            .ToListAsync();

        if (entries.Count == 0)
            return;

        foreach (var entry in entries)
            entry.IsSettled = true;

        var now = DateTime.Now;
        var total = -entries.Sum(entry => entry.AmountCollected);
        await settlements.AddAsync(new Settlement
        {
            UserId = deliveryId,
            FromDate = entries.Min(entry => entry.CollectionDate),
            ToDate = now,
            TotalAmount = Math.Abs(total),
            Direction = BalanceDirections.FromSigned(total),
            Notes = "تسليم النقد المحصل من العميل",
            DeliveryCashCollections = entries
        });
    }

    public static DateTime EndOfDay(DateTime date) =>
        date.Date == DateTime.MaxValue.Date ? DateTime.MaxValue : date.Date.AddDays(1).AddTicks(-1);

    private async Task<ApiResponse<string>?> ValidateAsync(int userId, DateTime from, DateTime to)
    {
        if (from == default || to == default || from > to)
            return new ApiResponse<string>(localization[JsonKey.InvalidDateRange], false, 400);

        if (!await users.IsExists(user => user.Id == userId))
        {
            var message = string.Format(localization[JsonKey.NotFound], $"المستخدم {userId}");
            return new ApiResponse<string>(message, false, 404);
        }

        return null;
    }

    private ApiResponse<string> NoData() => new(localization[JsonKey.NoDataToSettle], false, 400);

    private async Task<ApiResponse<string>> SaveAsync(Settlement settlement)
    {
        await settlements.AddAsync(settlement);
        try
        {
            await unitOfWork.Complete();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new ApiResponse<string>("تغيّرت إحدى الحركات أثناء التسوية. حدّث البيانات وحاول مرة أخرى.", false, 409);
        }

        var message = string.Format(localization[JsonKey.AddSucess], $"التسوية {settlement.Id}");
        return new ApiResponse<string>(message, true, 200);
    }
}
