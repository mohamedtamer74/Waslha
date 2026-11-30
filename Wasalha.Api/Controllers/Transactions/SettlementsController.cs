
using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Transactions
{
    [HideFromSwagger(nameof(Add), nameof(Update), nameof(Delete))]
    public class SettlementsController : BaseApiController<Settlement, SettlementDto, SettlementRequestDto>
    {
        private readonly IBaseRepository<User> _userRepository;
        private readonly SettlementService _settlementService;
        private bool CanManageFinance => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Accountant);

        protected override IQueryable<Settlement> ReadQuery()
        {
            var userId = User.GetUserId();
            return CanManageFinance ? base.ReadQuery() : base.ReadQuery().Where(row => row.UserId == userId);
        }

        public SettlementsController(IServiceProvider serviceProvider, IStringLocalizer<Settlement> localization,
            IBaseRepository<User> userRepository, SettlementService settlementService) : base(serviceProvider, localization)
        {
            _userRepository = userRepository;
            _settlementService = settlementService;
        }

        [NonAction]
        public override Task<IActionResult> Add(SettlementRequestDto request) =>
            throw new NotSupportedException();

        [NonAction]
        public override Task<IActionResult> Update(int id, SettlementRequestDto request) =>
            throw new NotSupportedException();

        [NonAction]
        public override Task<IActionResult> Delete(int id) =>
            throw new NotSupportedException();

        #region Read
        [HttpPost("[action]/{userId}")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllSettlementsForUserId(BaseSpecPrams<SettlementDto> baseSpecPrams, int userId)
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
                .Where(s => s.UserId == userId)
                .ProjectToType<SettlementDto>()
                .DynamicSearch(baseSpecPrams)
                .DynamicSort(baseSpecPrams.SortColumn, baseSpecPrams.SortDirection);
            int totalItems = await query.CountAsync();
            var data = new List<SettlementDto>();
            if (!baseSpecPrams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((baseSpecPrams.pageIndex - 1) * baseSpecPrams.pageSize)
                    .Take(baseSpecPrams.pageSize)
                    .ToListAsync();
            var pagedResult = new Pagination<SettlementDto>(
                baseSpecPrams.pageIndex,
                baseSpecPrams.pageSize,
                data.Count,
                data,
                totalItems
            );
            return Ok(pagedResult);
        }
        #endregion

        [HttpGet("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        public async Task<IActionResult> GetSettlementPreview([FromQuery] SettlementRequestDto request, [FromQuery] bool wallet)
        {
            var result = await _settlementService.PreviewAsync(request.UserId, request.FromDate, request.ToDate, wallet);
            return StatusCode(result.StatusCode, result);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> AddPerOrderSettlement([FromQuery] SettlementRequestDto request)
        {
            var result = await _settlementService.SettleDeliveryEarningsAsync(
                request.UserId, request.FromDate, request.ToDate, request.Notes, request.ExpectedCount,
                request.ExpectedTotal, request.ExpectedDirection);
            return StatusCode(result.StatusCode, result);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> AddWalletSettlement([FromQuery] SettlementRequestDto request)
        {
            var result = await _settlementService.SettleWalletAsync(
                request.UserId, request.FromDate, request.ToDate, request.Notes, request.ExpectedCount,
                request.ExpectedTotal, request.ExpectedDirection);
            return StatusCode(result.StatusCode, result);
        }
    }
}
