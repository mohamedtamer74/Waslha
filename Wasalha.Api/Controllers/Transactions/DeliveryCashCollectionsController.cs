
using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Transactions
{
    [HideFromSwagger(nameof(Add), nameof(Update), nameof(Delete))]
    public class DeliveryCashCollectionsController : BaseApiController<DeliveryCashCollection, DeliveryCashCollectionDto, DeliveryCashCollectionDto>
    {
        private bool CanManageFinance => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Accountant);

        protected override IQueryable<DeliveryCashCollection> ReadQuery()
        {
            var userId = User.GetUserId();
            return CanManageFinance ? base.ReadQuery() : base.ReadQuery().Where(row => row.DeliveryId == userId);
        }
        #region Properties
        private readonly IBaseRepository<User> _userRepository;
        public DeliveryCashCollectionsController(IServiceProvider _serviceProvider, IStringLocalizer<DeliveryCashCollection> localization, IBaseRepository<User> userRepository) : base(_serviceProvider, localization)
        {
            _userRepository = userRepository;
        }
        #endregion
        [NonAction]
        public override Task<IActionResult> Add(DeliveryCashCollectionDto request) =>
            throw new NotSupportedException();

        [NonAction]
        public override Task<IActionResult> Update(int id, DeliveryCashCollectionDto request) =>
            throw new NotSupportedException();

        [NonAction]
        public override Task<IActionResult> Delete(int id) =>
            throw new NotSupportedException();

        #region Read
        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        public async Task<IActionResult> GetPendingHandovers([FromBody] BaseSpecPrams<DeliveryCashCollectionDto> page,
            [FromQuery] bool? ready, [FromQuery] bool? returns)
        {
            var query = _baseRepository.AsQueryable(entry => entry.Kind == DeliveryCashKind.CustomerCash
                && !entry.IsSettled && entry.SettlementId == null
                && ((entry.Order != null && entry.Order.DeliveryStatus == DeliveryStatus.Delivered)
                    || (entry.ReturnOrder != null && entry.ReturnOrder.DeliveryStatus == ReturnDeliveryStatus.PickedUp)))
                .AsNoTracking();
            if (returns.HasValue) query = query.Where(entry => (entry.ReturnOrderId != null) == returns);
            var rows = query.Select(entry => new
                {
                    entry.Id, entry.OrderId, entry.ReturnOrderId, entry.DeliveryId, DeliveryName = entry.Delivery.Name,
                    entry.AmountCollected,
                    Ready = entry.Order != null
                        ? entry.Order.OrderFinancial.IsDriverCashDelivered
                        : entry.ReturnOrder!.ReturnOrderFinancial.IsDriverCashDelivered
                });
            var totals = await rows.GroupBy(row => row.Ready)
                .Select(group => new { Ready = group.Key, Amount = group.Sum(row => row.AmountCollected), Count = group.Count() })
                .ToListAsync();
            if (ready.HasValue) rows = rows.Where(row => row.Ready == ready);
            var count = totals.Where(total => !ready.HasValue || total.Ready == ready).Sum(total => total.Count);
            var data = await rows.OrderByDescending(row => row.Id)
                .Skip((page.pageIndex - 1) * page.pageSize).Take(page.pageSize).ToListAsync();
            return Ok(new { data, itemsCount = count, pageIndex = page.pageIndex,
                pagesCount = (int)Math.Ceiling(count / (double)page.pageSize),
                pendingHandover = totals.Where(total => !total.Ready).Sum(total => total.Amount),
                pendingConfirmation = totals.Where(total => total.Ready).Sum(total => total.Amount) });
        }

        [HttpPost("[action]/{userId}")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllCollectionsForUserId(BaseSpecPrams<DeliveryCashCollectionDto> baseSpecPrams, int userId)
        {
            if (!CanManageFinance && User.GetUserId() != userId) return Forbid();
            var message = string.Empty;
            if (!await _userRepository.IsExists(x => x.Id == userId))
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {userId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            var query = _baseRepository.AsQueryable()
                .AsNoTracking()
                .Where(c => c.DeliveryId == userId)
                .ProjectToType<DeliveryCashCollectionDto>()
                .DynamicSearch(baseSpecPrams)
                .DynamicSort(baseSpecPrams.SortColumn, baseSpecPrams.SortDirection);
            int totalItems = await query.CountAsync();
            var data = new List<DeliveryCashCollectionDto>();
            if (!baseSpecPrams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((baseSpecPrams.pageIndex - 1) * baseSpecPrams.pageSize)
                    .Take(baseSpecPrams.pageSize)
                    .ToListAsync();
            var pagedResult = new Pagination<DeliveryCashCollectionDto>(
                baseSpecPrams.pageIndex,
                baseSpecPrams.pageSize,
                data.Count,
                data,
                totalItems
            );
            return Ok(pagedResult);
        }

        [HttpGet("[action]")]
        public async Task<IActionResult> GetAllCollectionsNotSettled([FromQuery] DeliveryCashCollectionFilterDto filter)
        {
            if (!CanManageFinance && User.GetUserId() != filter.UserId) return Forbid();
            if (!await _userRepository.IsExists(x => x.Id == filter.UserId))
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"UserId: {filter.UserId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            var start = filter.From.Date;
            var end = SettlementService.EndOfDay(filter.To);
            var query = _baseRepository.AsQueryable()
                .AsNoTracking()
                .Where(c => c.DeliveryId == filter.UserId
                        && c.IsSettled == (filter.IsSettled ?? false)
                        && c.CollectionDate >= start && c.CollectionDate <= end);
            if (filter.Kind.HasValue)
                query = query.Where(c => c.Kind == filter.Kind.Value);
            else
                query = query.Where(c => c.Kind != DeliveryCashKind.CustomerCash);

            var totalAmount = await query.SumAsync(c => c.AmountCollected);

            return Ok(new ApiResponse<decimal>(totalAmount));
        }

        #endregion
    }
}
