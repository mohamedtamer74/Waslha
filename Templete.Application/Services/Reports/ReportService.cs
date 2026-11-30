
namespace Templete.Application.Services;

public class ReportService : IReportService
{
    #region Properties
    private readonly IBaseRepository<Order> _orderRepository;
        private readonly IBaseRepository<ReturnOrder> _returns;
    private readonly IBaseRepository<User> _userRepository;
    private readonly IBaseRepository<Wallet> _walletRepository;
    private readonly IStringLocalizer<ReportService> _localizer;

    public ReportService(IBaseRepository<Order> orderRepository, IBaseRepository<User> userRepository,
        IBaseRepository<Wallet> walletRepository, IStringLocalizer<ReportService> localizer, IBaseRepository<ReturnOrder> returns)
    {
        _orderRepository = orderRepository;
        _returns = returns;
        _userRepository = userRepository;
        _walletRepository = walletRepository;
        _localizer = localizer;
    }
    #endregion

    #region Public Methods
    public async Task<BusinessSalesReportDto?> GetBusinessSalesReportAsync(BusinessSalesReportRequestDto request, int? merchantId = null)
    {
        var query = _orderRepository.AsQueryable()
            .AsNoTracking()
            .Where(o => o.BusinessId == request.BusinessId
                     && (merchantId == null || o.Business.MerchantId == merchantId)
                     && o.CreateDate >= request.From
                     && o.CreateDate <= request.To);

        var report = await query
            .GroupBy(o => new { o.BusinessId, o.Business.Name })
            .Select(g => new BusinessSalesReportDto
            {
                BusinessId = g.Key.BusinessId,
                BusinessName = g.Key.Name,
                TotalSales = g.Sum(x => x.OrderFinancial.MerchantShare),
                OrdersCount = g.Count()
            })
            .FirstOrDefaultAsync();

        return report;
    }

    public async Task<CompanyProfitDto> GetCompanyProfitReportAsync(CompanyProfitRequestDto request)
    {
        // نجمع نتيجة الطلبات المنشأة في الفترة وكل مرتجعاتها، بما فيها المحاولات التي سُجّلت بعد نهاية الفترة.
        var orders = _orderRepository.AsQueryable(row => row.CreateDate >= request.From && row.CreateDate <= request.To
            && row.OrderFinancial != null).AsNoTracking();
        var returns = _returns.AsQueryable(row => row.Order.CreateDate >= request.From && row.Order.CreateDate <= request.To
            && row.ReturnOrderFinancial != null).AsNoTracking();
        var orderTotals = await orders
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Net = group.Sum(row => row.OrderFinancial.CompanyShare),
                Count = group.Count(row => row.DeliveryStatus == DeliveryStatus.Delivered)
            })
            .FirstOrDefaultAsync();
        var returnTotals = await returns.GroupBy(_ => 1).Select(group => new
        {
            Net = group.Sum(row => row.ReturnOrderFinancial.CompanyShare),
            Count = group.Count(row => row.DeliveryStatus == ReturnDeliveryStatus.PickedUp),
            Refunds = group.Sum(row => row.ReturnOrderFinancial.TotalRefundToCustomer)
        }).FirstOrDefaultAsync();
        var orderEarnings = await orders.SelectMany(row => row.OrderFinancial.DeliveryShares).SumAsync(row => row.Amount);
        var returnEarnings = await returns.SelectMany(row => row.ReturnOrderFinancial.DeliveryShares).SumAsync(row => row.Amount);
        var orderNet = orderTotals?.Net ?? 0m;
        var returnNet = returnTotals?.Net ?? 0m;
        var total = orderNet + returnNet;

        return new CompanyProfitDto
        {
            TotalCompanyProfit = Math.Abs(total),
            ProfitDirection = BalanceDirections.FromSigned(total),
            TotalOrders = orderTotals?.Count ?? 0,
            PickedUpReturns = returnTotals?.Count ?? 0,
            CustomerRefunds = returnTotals?.Refunds ?? 0m,
            Orders = ProfitBreakdown(orderNet, orderEarnings),
            Returns = ProfitBreakdown(returnNet, returnEarnings)
        };
    }

    private static CompanyProfitBreakdown ProfitBreakdown(decimal net, decimal earnings) =>
        new(net + earnings, earnings, Math.Abs(net), BalanceDirections.FromSigned(net));

    public async Task<ApiResponse<MerchantReportDto>> GetMerchantReportAsync(MerchantReportRequestDto request)
    {
        var merchant = await _userRepository.AsQueryable()
            .AsNoTracking()
            .Where(u => u.Id == request.MerchantId && u.UserRoles.Any(link => link.Role.Name == AppRoles.Merchant))
            .Select(u => new
            {
                u.Id,
                u.Name
            })
            .FirstOrDefaultAsync();

        if (merchant == null)
        {
            var msg = string.Format(_localizer[JsonKey.NotFound], $"MerchantId: {request.MerchantId}");
            return new ApiResponse<MerchantReportDto>(msg, false, 404);
        }

        var orderRows = await _orderRepository.AsQueryable()
            .AsNoTracking()
            .Where(o => o.Business.MerchantId == request.MerchantId
                     && o.CreateDate >= request.From
                     && o.CreateDate <= request.To)
            .Select(o => new
            {
                HasAttempt = o.DeliveryAttempts.Any(),
                Summary = new OrderSummaryDto
                {
                    OrderId = o.Id,
                    Status = o.DeliveryStatus,
                    OrderValue = o.OrderPrice,
                    PaidToMerchant = o.OrderFinancial != null ? o.OrderFinancial.MerchantShare : 0m
                }
            })
            .ToListAsync();

        var orders = orderRows.Select(row => row.Summary).ToList();
        var netPayable = await _walletRepository.AsQueryable(w => w.UserId == request.MerchantId)
            .AsNoTracking()
            .SelectMany(w => w.Transactions)
            .Where(t => t.Type == TransactionType.Credit || t.Type == TransactionType.Debit)
            .SumAsync(t => t.Type == TransactionType.Credit ? t.Amount : -t.Amount);

        var report = new MerchantReportDto
        {
            MerchantId = merchant.Id,
            MerchantName = merchant.Name,

            TotalOrders = orders.Count,
            TotalAttemptedOrders = orderRows.Count(o => o.HasAttempt),
            DeliveredOrders = orders.Count(o => o.Status == DeliveryStatus.Delivered),
            ReturnToMerchantOrders = orders.Count(o => o.Status == DeliveryStatus.ReturnedToMerchant),
            CancelledOrders = orders.Count(o => o.Status == DeliveryStatus.Cancelled),

            TotalOrderValue = orders.Sum(o => o.OrderValue),
            NetPayableToMerchant = Math.Abs(netPayable),
            NetPayableDirection = BalanceDirections.FromSigned(netPayable),

            Orders = orders
        };

        return new ApiResponse<MerchantReportDto>(report);
    }

    public async Task<ApiResponse<DriverReportDto>> GetDriverReportAsync(DriverReportRequestDto request)
    {
        var driver = await _userRepository.AsQueryable()
            .AsNoTracking()
            .Where(u => u.Id == request.DriverId && u.UserRoles.Any(link => link.Role.Name == AppRoles.Delivery))
            .Select(u => new { u.Id, u.Name, u.DeliveryEarningMethod }) 
            .FirstOrDefaultAsync();

        if (driver == null)
        {
            var msg = string.Format(_localizer[JsonKey.NotFound], $"DriverId: {request.DriverId}");
            return new ApiResponse<DriverReportDto>(msg, false, 404);
        }

        var perOrder = driver.DeliveryEarningMethod == DeliveryEarningMethod.PerOrder;
        var orderRows = await _orderRepository.AsQueryable()
            .AsNoTracking()
            .Where(o => o.CreateDate >= request.From && o.CreateDate <= request.To &&
                       (o.DeliveryId == request.DriverId || o.DeliveryAttempts.Any(a => a.DeliveryId == request.DriverId)))
            .Select(o => new
            {
                AssignedToDriver = o.DeliveryId == request.DriverId,
                Earnings = perOrder && o.OrderFinancial != null
                    ? o.OrderFinancial.DeliveryShares.Where(s => s.DeliveryId == request.DriverId).Sum(s => s.Amount)
                    : 0m,
                Summary = new DriverOrderDto
                {
                    OrderId = o.Id,
                    Status = o.DeliveryStatus,
                    OrderDeliveryPrice = o.DeliveryPrice,
                    IsOrderPaid = o.IsOrderPaid,
                    Attempts = o.DeliveryAttempts
                        .Where(a => a.DeliveryId == request.DriverId)
                        .Select(a => new DriverAttemptDto
                        {
                            AttemptNumber = a.AttemptNumber,
                            DeliveryPrice = a.DeliveryPrice,
                            IsPaid = a.IsPaid
                        }).ToList()
                }
            })
            .ToListAsync();

        var totalEarnings = driver.DeliveryEarningMethod == DeliveryEarningMethod.Wallet
            ? await _walletRepository.AsQueryable(w => w.UserId == request.DriverId)
                .AsNoTracking()
                .SelectMany(w => w.Transactions)
                .Where(t => t.Type == TransactionType.Credit && t.CreateDate >= request.From && t.CreateDate <= request.To)
                .SumAsync(t => t.Amount)
            : orderRows.Sum(row => row.Earnings);

        var report = new DriverReportDto
        {
            DriverId = driver.Id,
            DriverName = driver.Name,

            TotalOrders = orderRows.Count(row => row.AssignedToDriver),
            SuccessfulOrders = orderRows.Count(row => row.AssignedToDriver && row.Summary.Status == DeliveryStatus.Delivered),
            ReturnedOrders = orderRows.Count(row => row.AssignedToDriver && row.Summary.Status == DeliveryStatus.ReturnedToMerchant),
            CancelledOrders = orderRows.Count(row => row.AssignedToDriver && row.Summary.Status == DeliveryStatus.Cancelled),

            TotalEarnings = totalEarnings,

            Orders = orderRows.Select(row => row.Summary).ToList()
        };

        return new ApiResponse<DriverReportDto>(report);
    }
    #endregion
}
