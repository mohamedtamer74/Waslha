using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Orders
{
    public class DeliveryAttemptsController : BaseApiController<DeliveryAttempt, DeliveryAttemptDto, DeliveryAttemptRequestDto>
    {
        #region Properties
        private readonly IBaseRepository<Order> _orderRepository;
        public DeliveryAttemptsController(IServiceProvider _serviceProvider, IStringLocalizer<DeliveryAttempt> localization, IBaseRepository<Order> orderRepository) : base(_serviceProvider, localization)
        {
            _orderRepository = orderRepository;
        }
        #endregion

        #region Read
        protected override IQueryable<DeliveryAttempt> ReadQuery()
        {
            var ids = _unitOfWork.repository<Business>().AsQueryable().ForAccount(User, includeAdmin: true)
                .Select(business => business.Id);
            return base.ReadQuery().Where(row => ids.Contains(row.Order.BusinessId));
        }

        protected override IQueryable<DeliveryAttempt> WriteQuery() => ReadQuery();

        [Authorize(Roles = AppRoles.Admin)]
        public override Task<IActionResult> Delete(int id) => base.Delete(id);

        [Authorize(Roles = AppRoles.Admin)]
        public override Task<IActionResult> Update(int id, [FromBody] DeliveryAttemptRequestDto request) => base.Update(id, request);

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllDeliveryAttemptsByOrderId([FromBody] BaseSpecPrams<DeliveryAttemptDto> specParams, int orderId)
        {
            var query = ReadQuery().Where(row => row.OrderId == orderId)
                .AsNoTracking()
                .ProjectToType<DeliveryAttemptDto>()
                .DynamicSearch(specParams)
                .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<DeliveryAttemptDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                    .Take(specParams.pageSize)
                    .ToListAsync();
            var pagedResult = new Pagination<DeliveryAttemptDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }
        #endregion

        #region Write
        [Authorize(Roles = AppRoles.Merchant)]
        public override async Task<IActionResult> Add([FromBody] DeliveryAttemptRequestDto request)
        {
            if (!Enum.IsDefined(request.Payer))
                return BadRequest(new ApiResponse<string>("اختار دافع رسوم المحاولة.", false));
            var message = string.Empty;
            var userId = User.GetUserId();

            var details = await _orderRepository.AsQueryable(x => x.Id == request.OrderId && x.Business.MerchantId == userId)
                .Select(x => new
                {
                    Order = x,
                    x.Area.DeliveryPrice,
                    x.Business.Merchant.FreeDeliveryRetries,
                    AttemptCount = x.DeliveryAttempts.Count(),
                    FreeAttempts = x.DeliveryAttempts.Count(attempt => attempt.IsFree)
                })
                .FirstOrDefaultAsync();

            if (details == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {request.OrderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            var order = details.Order;
            if (order.DeliveryStatus != DeliveryStatus.Cancelled && order.DeliveryStatus != DeliveryStatus.ReturnedToMerchant)
            {
                message = _localization[JsonKey.InvalidDeliveryStatus];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            var deliveryAttempt = request.Adapt<DeliveryAttempt>();
            deliveryAttempt.AttemptNumber = details.AttemptCount + 1;
            deliveryAttempt.AttemptDate = DateTime.Now;
            if (request.Payer == Payer.Free)
            {
                // دي للوردر الواحد بس
                if (details.FreeAttempts >= details.FreeDeliveryRetries)
                {
                    message = _localization[JsonKey.DeliveryAttemptsExceeded];
                    return StatusCode(400, new ApiResponse<string>(message));
                }

                deliveryAttempt.IsFree = true;
                deliveryAttempt.DeliveryPrice = 0;
            }
            else
            {
                deliveryAttempt.IsFree = false;
                deliveryAttempt.DeliveryPrice = details.DeliveryPrice;
                deliveryAttempt.Payer = request.Payer;
            }


            order.StatusHistory.Add(new OrderStatusHistory
            {
                Status = DeliveryStatus.Pending,
                Note = Notes.Retry.RevertedToPending
            });

            order.DeliveryStatus = DeliveryStatus.Pending;
            order.DeliveryId = null;
            _orderRepository.Update(order);

            await _baseRepository.AddAsync(deliveryAttempt);
            try { await _unitOfWork.Complete(); }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new ApiResponse<string>("حالة الطلب اتغيّرت. حدّث الصفحة قبل طلب محاولة جديدة.", false));
            }
            message = string.Format(_localization[JsonKey.AddSucess], $"Delivery Attempt: {deliveryAttempt.Id}");
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion
    }
}
