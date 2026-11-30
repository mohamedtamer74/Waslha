using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Orders;

[ApiController]
[Authorize(Roles = OrderBusinessAccess.Readers)]
[Route("api/business-reports")]
public sealed class BusinessReportsController(IBaseRepository<Business> businesses,
    IBaseRepository<Order> orders, IBaseRepository<ReturnOrder> returns) : ControllerBase
{
    private const int PageSize = 20;

    [HttpGet]
    public async Task<IActionResult> Get(DateOnly from, DateOnly to, int? businessId, bool isReturn = false,
        int? status = null, int page = 1, int? merchantId = null, int? courierId = null,
        CancellationToken cancellationToken = default)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        if (!isAdmin && (merchantId.HasValue || courierId.HasValue)) return Forbid();

        if (from == default || to < from || page < 1 || page > int.MaxValue / PageSize
            || (status.HasValue && !(isReturn ? Enum.IsDefined((ReturnDeliveryStatus)status.Value)
                : Enum.IsDefined((DeliveryStatus)status.Value))))
            return BadRequest(new { message = "راجع الفترة والحالة ورقم الصفحة." });

        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.ToDateTime(TimeOnly.MaxValue);
        var scope = businesses.AsQueryable().ForAccount(User, includeAdmin: true);
        if (businessId.HasValue) scope = scope.Where(business => business.Id == businessId);
        if (merchantId.HasValue) scope = scope.Where(business => business.MerchantId == merchantId);
        var businessIds = scope.Select(business => business.Id);

        var rows = isReturn
            ? returns.AsQueryable(row => businessIds.Contains(row.Order.BusinessId)
                && row.CreateDate >= start && row.CreateDate <= end
                && (!courierId.HasValue || row.DeliveryId == courierId)).AsNoTracking()
                .Select(row => new ReportRow
                {
                    Id = row.Id, OrderId = row.OrderId, BusinessName = row.Order.Business.Name,
                    CustomerName = row.Order.CustomerName, Status = (int)row.DeliveryStatus,
                    CreatedAt = row.CreateDate, ReturnType = (int)row.ReturnStatus,
                    MerchantName = isAdmin ? row.Order.Business.Merchant.Name : null,
                    CourierName = isAdmin && row.Delivery != null ? row.Delivery.Name : null
                })
            : orders.AsQueryable(row => businessIds.Contains(row.BusinessId)
                && row.CreateDate >= start && row.CreateDate <= end
                && (!courierId.HasValue || row.DeliveryId == courierId)).AsNoTracking()
                .Select(row => new ReportRow
                {
                    Id = row.Id, OrderId = row.Id, BusinessName = row.Business.Name,
                    CustomerName = row.CustomerName, Status = (int)row.DeliveryStatus,
                    CreatedAt = row.CreateDate,
                    MerchantName = isAdmin ? row.Business.Merchant.Name : null,
                    CourierName = isAdmin && row.Delivery != null ? row.Delivery.Name : null
                });

        var statusCounts = await rows.GroupBy(row => row.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .OrderBy(group => group.Status).ToListAsync(cancellationToken);
        var count = statusCounts.Where(row => !status.HasValue || row.Status == status).Sum(row => row.Count);
        if (status.HasValue) rows = rows.Where(row => row.Status == status);

        var data = await rows.OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
        return Ok(new { Data = data, StatusCounts = statusCounts, ItemsCount = count, PageIndex = page,
            PagesCount = (int)Math.Ceiling(count / (double)PageSize) });
    }

    public sealed class ReportRow
    {
        public int Id { get; init; }
        public int OrderId { get; init; }
        public string BusinessName { get; init; } = "";
        public string CustomerName { get; init; } = "";
        public string? MerchantName { get; init; }
        public string? CourierName { get; init; }
        public int Status { get; init; }
        public DateTime CreatedAt { get; init; }
        public int? ReturnType { get; init; }
    }
}
