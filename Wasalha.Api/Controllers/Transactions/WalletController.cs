using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Transactions
{
    [HideFromSwagger(nameof(Update))]
    public class WalletController(
        IServiceProvider serviceProvider,
        IStringLocalizer<Wallet> localization,
        IBaseRepository<Transaction> transactions,
        IBaseRepository<User> users,
        IBaseRepository<DeliveryCashCollection> collections)
        : BaseApiController<Wallet, WalletDto, WalletRequestDto>(serviceProvider, localization)
    {
        private bool CanManageFinance => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Accountant);

        protected override IQueryable<Wallet> ReadQuery()
        {
            var userId = User.GetUserId();
            return CanManageFinance ? base.ReadQuery() : base.ReadQuery().Where(wallet => wallet.UserId == userId);
        }

        [HttpGet("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        public async Task<IActionResult> GetFinanceAccounts([FromQuery] string? search, [FromQuery] bool couriers = false,
            [FromQuery] bool merchants = false)
        {
            var name = search?.Trim();
            var existingWallets = _baseRepository.AsQueryable();
            var role = couriers ? AppRoles.Delivery : AppRoles.Merchant;
            var settlementAccounts = couriers || merchants;
            var candidates = users.AsQueryable(user => settlementAccounts
                ? user.UserRoles.Any(link => link.Role.Name == role)
                : !existingWallets.Any(wallet => wallet.UserId == user.Id));
            if (!string.IsNullOrEmpty(name))
                candidates = candidates.Where(user => user.Name.Contains(name) || (user.UserName != null && user.UserName.Contains(name)));
            var query = candidates.AsNoTracking().OrderBy(user => user.Name).ThenBy(user => user.Id);
            return Ok(await (settlementAccounts ? query : query.Take(30))
                .Select(user => new { user.Id, user.Name, Username = user.UserName,
                    WalletBalance = settlementAccounts ? existingWallets.Where(wallet => wallet.UserId == user.Id)
                        .Select(wallet => (decimal?)wallet.Balance).FirstOrDefault() : null,
                    WalletDirection = settlementAccounts ? existingWallets.Where(wallet => wallet.UserId == user.Id)
                        .Select(wallet => (BalanceDirection?)wallet.BalanceDirection).FirstOrDefault() : null }).ToListAsync());
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetWalletTotals()
        {
            var balances = await _baseRepository.AsQueryable().AsNoTracking()
                .GroupBy(wallet => wallet.BalanceDirection)
                .Select(group => new { Direction = group.Key, Amount = group.Sum(wallet => wallet.Balance) })
                .ToListAsync();

            var openCollections = await collections.AsQueryable(entry => !entry.IsSettled)
                .AsNoTracking()
                .GroupBy(entry => entry.Kind == DeliveryCashKind.CustomerCash)
                .Select(group => new { IsCustomerCash = group.Key, Amount = group.Sum(entry => entry.AmountCollected) })
                .ToListAsync();

            return Ok(new ApiResponse<WalletTotalsDto>(new WalletTotalsDto
            {
                TotalCredit = (balances.SingleOrDefault(item => item.Direction == BalanceDirection.Credit)?.Amount ?? 0m) +
                    (openCollections.SingleOrDefault(item => !item.IsCustomerCash)?.Amount ?? 0m),
                TotalDebit = (balances.SingleOrDefault(item => item.Direction == BalanceDirection.Debit)?.Amount ?? 0m) +
                    (openCollections.SingleOrDefault(item => item.IsCustomerCash)?.Amount ?? 0m)
            }));
        }

        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        public override async Task<IActionResult> Add([FromBody] WalletRequestDto request)
        {
            if (!await users.IsExists(user => user.Id == request.UserId))
                return Error(JsonKey.NotFound, 404, $"المستخدم {request.UserId}");

            if (await _baseRepository.IsExists(wallet => wallet.UserId == request.UserId))
                return Error(JsonKey.AlreadyExist, 409, $"محفظة المستخدم {request.UserId}");

            var openingAmount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
            if (request.Amount < 0m || (request.Direction is { } openingDirection &&
                (!Enum.IsDefined(openingDirection) || (openingAmount > 0m && openingDirection == BalanceDirection.Balanced))))
                return Error(JsonKey.InvalidData, 400);
            var wallet = new Wallet { UserId = request.UserId };
            if (openingAmount != 0m)
            {
                var type = request.Direction == BalanceDirection.Debit
                    ? TransactionType.Debit : TransactionType.Credit;
                wallet.Post(type, openingAmount, "رصيد افتتاحي");
            }

            await _baseRepository.AddAsync(wallet);
            return await CompleteAsync(JsonKey.AddSucess, () => $"المحفظة {wallet.Id}");
        }

        [NonAction]
        public override Task<IActionResult> Update(int id, WalletRequestDto request) =>
            throw new NotSupportedException();

        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        public override async Task<IActionResult> Delete(int id)
        {
            var wallet = await _baseRepository.GetAsync(item => item.Id == id);
            if (wallet is null)
                return Error(JsonKey.NotFound, 404, $"المحفظة {id}");

            if (wallet.Balance != 0m || await transactions.IsExists(transaction => transaction.WalletId == id))
                return Conflict(new ApiResponse<string>("لا يمكن حذف محفظة لها رصيد أو حركات مالية.", false, 409));

            _baseRepository.Delete(wallet);
            return await CompleteAsync(JsonKey.deleteSucess, () => $"المحفظة {id}");
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public Task<IActionResult> Credit(TransactionRequestDto request) =>
            PostAsync(request, TransactionType.Credit);

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public Task<IActionResult> Debit(TransactionRequestDto request) =>
            PostAsync(request, TransactionType.Debit);

        private async Task<IActionResult> PostAsync(TransactionRequestDto request, TransactionType type)
        {
            var amount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
            if (amount <= 0m)
                return Error(JsonKey.InvalidData, 400);

            var wallet = await _baseRepository.GetAsync(item => item.UserId == request.UserId);
            if (wallet is null)
            {
                if (!await users.IsExists(user => user.Id == request.UserId))
                    return Error(JsonKey.NotFound, 404, $"المستخدم {request.UserId}");
                return Error(JsonKey.NotFound, 409, $"محفظة المستخدم {request.UserId}");
            }

            wallet.Post(type, amount, request.Note);
            return await CompleteAsync(JsonKey.UpdateSucess, () => $"المحفظة {wallet.Id}");
        }

        private async Task<IActionResult> CompleteAsync(string messageKey, Func<string> description)
        {
            try
            {
                await _unitOfWork.Complete();
                return Ok(new ApiResponse<string>(string.Format(_localization[messageKey], description())));
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new ApiResponse<string>("تغيّر رصيد المحفظة أثناء الحفظ. حدّث البيانات وحاول مرة أخرى.", false, 409));
            }
        }

        private IActionResult Error(string messageKey, int status, string? description = null) =>
            StatusCode(status, new ApiResponse<string>(string.Format(_localization[messageKey], description), false, status));
    }
}
