
namespace Wasalha.Api.Controllers.Transactions
{
    [HideFromSwagger(nameof(Add), nameof(Update), nameof(Delete))]
    public class TransactionsController : BaseApiController<Transaction, TransactionDto, TransactionRequestDto>
    {
        private bool CanViewUser(int? id) => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Accountant)
            || (id.HasValue && User.GetUserId() == id);

        protected override IQueryable<Transaction> ReadQuery()
        {
            var userId = User.GetUserId();
            return CanViewUser(null) ? base.ReadQuery() : base.ReadQuery().Where(row => row.Wallet.UserId == userId);
        }
        #region Properties
        private readonly IBaseRepository<User> _userRepository;
        public TransactionsController(IServiceProvider _serviceProvider, IStringLocalizer<Transaction> localization, IBaseRepository<User> userRepository) : base(_serviceProvider, localization)
        {
            _userRepository = userRepository;
        }
        #endregion

        [NonAction]
        public override Task<IActionResult> Add(TransactionRequestDto request) =>
            throw new NotSupportedException();

        [NonAction]
        public override Task<IActionResult> Update(int id, TransactionRequestDto request) =>
            throw new NotSupportedException();

        [NonAction]
        public override Task<IActionResult> Delete(int id) =>
            throw new NotSupportedException();

        #region Read
        [HttpPost("[action]/{userId}")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllTransactionForUserId(BaseSpecPrams<TransactionDto> baseSpecPrams, int userId)
        {
            if (!CanViewUser(userId)) return Forbid();
            var message = string.Empty;
            if (!await _userRepository.IsExists(x => x.Id == userId))
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {userId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            var query = _baseRepository.AsQueryable()
                .AsNoTracking()
                .Where(t => t.Wallet.UserId == userId)
                .ProjectToType<TransactionDto>()
                .DynamicSearch(baseSpecPrams)
                .DynamicSort(baseSpecPrams.SortColumn, baseSpecPrams.SortDirection);
            int totalItems = await query.CountAsync();
            var data = new List<TransactionDto>();
            if (!baseSpecPrams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((baseSpecPrams.pageIndex - 1) * baseSpecPrams.pageSize)
                    .Take(baseSpecPrams.pageSize)
                    .ToListAsync();
            var pagedResult = new Pagination<TransactionDto>(
                baseSpecPrams.pageIndex,
                baseSpecPrams.pageSize,
                data.Count,
                data,
                totalItems
            );
            return Ok(pagedResult);
        }

        [HttpGet("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllTransactionsSettled([FromQuery] TransactionFilterDto filter)
        {
            if (!CanViewUser(filter.UserId)) return Forbid();
            if (!await _userRepository.IsExists(x => x.Id == filter.UserId))
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"UserId: {filter.UserId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            var start = filter.From.Date;
            var end = SettlementService.EndOfDay(filter.To);
            var totalAmount = await _baseRepository
                .AsQueryable()
                .AsNoTracking()
                .Where(t => t.Wallet.UserId == filter.UserId
                            && t.IsSettled == (filter.IsSettled ?? false)
                            && !t.IsSettlementAdjustment
                            && t.CreateDate >= start && t.CreateDate <= end)
                .SumAsync(t => t.Type == TransactionType.Debit ? -t.Amount : t.Amount);

            return Ok(new ApiResponse<decimal>(totalAmount));
        }
        #endregion
    }
}
