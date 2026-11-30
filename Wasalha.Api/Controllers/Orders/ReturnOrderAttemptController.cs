using Microsoft.AspNetCore.Authorization;

using Microsoft.Data.SqlClient;
using System.Data;
using Templete.Infrastructure.DataConfig;

namespace Wasalha.Api.Controllers.Orders
{
    public class ReturnOrderAttemptController : BaseApiController<ReturnOrderAttempt, ReturnOrderAttemptDto, ReturnOrderAttemptRequestDto>
    {
        private readonly IBaseRepository<ReturnOrder> _returnOrderRepository;
        private readonly IBaseRepository<Area> _areaRepository;
        private readonly TempleteContext _context;
        public ReturnOrderAttemptController(IServiceProvider _serviceProvider, IStringLocalizer<ReturnOrderAttempt> localization,
            IBaseRepository<ReturnOrder> returnOrderRepository, IBaseRepository<Area> areaRepository,
            TempleteContext context) : base(_serviceProvider, localization)
        {
            _returnOrderRepository = returnOrderRepository;
            _areaRepository = areaRepository;
            _context = context;
        }

        protected override IQueryable<ReturnOrderAttempt> ReadQuery()
        {
            var ids = _unitOfWork.repository<Business>().AsQueryable().ForAccount(User, includeAdmin: true)
                .Select(business => business.Id);
            return base.ReadQuery().Where(row => ids.Contains(row.ReturnOrder.Order.BusinessId));
        }

        protected override IQueryable<ReturnOrderAttempt> WriteQuery() => ReadQuery();

        [Authorize(Roles = AppRoles.Admin)]
        public override Task<IActionResult> Delete(int id) => base.Delete(id);

        [Authorize(Roles = AppRoles.Admin)]
        public override Task<IActionResult> Update(int id, [FromBody] ReturnOrderAttemptRequestDto request) => base.Update(id, request);

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllReturnOrderAttemptsByReturnOrderId([FromBody] BaseSpecPrams<ReturnOrderAttemptDto> specParams, int returnOrderId)
        {
            var query = ReadQuery().Where(row => row.ReturnOrderId == returnOrderId)
                .AsNoTracking()
                .ProjectToType<ReturnOrderAttemptDto>()
                .DynamicSearch(specParams)
                .DynamicSort(specParams.SortColumn, specParams.SortDirection);
            int totalItems = await query.CountAsync();
            var data = new List<ReturnOrderAttemptDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                    .Take(specParams.pageSize)
                    .ToListAsync();
            var pagedResult = new Pagination<ReturnOrderAttemptDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }

        [Authorize(Roles = AppRoles.Merchant)]
        public override async Task<IActionResult> Add([FromBody] ReturnOrderAttemptRequestDto request)
        {
            if (!Enum.IsDefined(request.Payer))
                return BadRequest(new ApiResponse<string>("اختار دافع رسوم المحاولة.", false));
            var message = string.Empty;
            var userId = User.GetUserId();

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var details = await _returnOrderRepository.AsQueryable(x => x.Id == request.ReturnOrderId && x.Order.Business.MerchantId == userId)
                .Select(x => new
                {
                    ReturnOrder = x,
                    x.Order.AreaId,
                    x.Order.Business.Merchant.FreeDeliveryRetries,
                    HasOtherOpenReturn = x.Order.ReturnOrders.Any(row => row.Id != x.Id
                        && (row.DeliveryStatus == ReturnDeliveryStatus.Pending || row.DeliveryStatus == ReturnDeliveryStatus.OutForDelivery
                            || row.DeliveryStatus == ReturnDeliveryStatus.PickupInProgress)),
                    AttemptCount = x.ReturnAttempts.Count(),
                    FreeAttempts = x.ReturnAttempts.Count(attempt => attempt.IsFree)
                })
                .FirstOrDefaultAsync();

            if (details == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"ReturnOrderId: {request.ReturnOrderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            var returnOrder = details.ReturnOrder;
            if (details.HasOtherOpenReturn)
                return Conflict(new ApiResponse<string>("فيه مرتجع مفتوح بالفعل على نفس الطلب.", false));
            if (returnOrder.DeliveryStatus != ReturnDeliveryStatus.Cancelled)
            {
                message = _localization[JsonKey.InvalidDeliveryStatus];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            var returnOrderAttempt = request.Adapt<ReturnOrderAttempt>();
            returnOrderAttempt.AttemptNumber = details.AttemptCount + 1;

            returnOrderAttempt.AttemptDate = DateTime.Now;
            if (request.Payer == Payer.Free)
            {
                // دي للوردر الواحد بس
                if (details.FreeAttempts >= details.FreeDeliveryRetries)
                {
                    message = _localization[JsonKey.DeliveryAttemptsExceeded];
                    return StatusCode(400, new ApiResponse<string>(message));
                }

                returnOrderAttempt.IsFree = true;
                returnOrderAttempt.DeliveryPrice = 0;
            }
            else
            {
                var deliveryPrice = await _areaRepository.AsQueryable(area => area.Id == details.AreaId)
                    .AsNoTracking()
                    .Select(area => (decimal?)area.DeliveryPrice)
                    .FirstOrDefaultAsync();
                if (deliveryPrice is null)
                {
                    message = string.Format(_localization[JsonKey.NotFound], $"AreaId: {details.AreaId}");
                    return StatusCode(404, new ApiResponse<string>(message, false));
                }

                returnOrderAttempt.IsFree = false;
                returnOrderAttempt.DeliveryPrice = deliveryPrice.Value;
                returnOrderAttempt.Payer = request.Payer;
            }

            returnOrder.StatusHistory.Add(new ReturnOrderStatusHistory
            {
                Status = ReturnDeliveryStatus.Pending,
                Notes = Notes.Retry.RevertedToPendingByMerchantRequest
            });

            returnOrder.DeliveryStatus = ReturnDeliveryStatus.Pending;
            returnOrder.DeliveryId = null;
            _returnOrderRepository.Update(returnOrder);

            await _baseRepository.AddAsync(returnOrderAttempt);
            try
            {
                await _unitOfWork.Complete();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException error) when (error is DbUpdateConcurrencyException
                || error.InnerException is SqlException { Number: 1205 })
            {
                return Conflict(new ApiResponse<string>("بيانات المرتجع اتغيّرت. حدّث الصفحة وحاول تاني.", false));
            }
            message = string.Format(_localization[JsonKey.AddSucess], $"Return Attempt: {returnOrderAttempt.Id}");
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
    }
}
