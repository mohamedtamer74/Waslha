
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using System.Data;
using Templete.Infrastructure.DataConfig;

namespace Wasalha.Api.Controllers.Orders
{
    public class ReturnOrderController : BaseApiController<ReturnOrder, ReturnOrderDto, ReturnOrderRequestDto>
    {
        #region Properites
        private readonly IOrderService _orderService;
        private readonly IBaseRepository<Order> _orderReposirtory;
        private readonly SettlementService _settlementService;
        private readonly TempleteContext _context;

        public ReturnOrderController(IServiceProvider _serviceProvider, IStringLocalizer<ReturnOrder> localization, IBaseRepository<Order> orderReposirtory, IOrderService orderService, SettlementService settlementService, TempleteContext context) : base(_serviceProvider, localization)
        {
            _orderReposirtory = orderReposirtory;
            _orderService = orderService;
            _settlementService = settlementService;
            _context = context;
        }
        #endregion

        #region Read
        protected override IQueryable<ReturnOrder> ReadQuery()
        {
            var ids = _unitOfWork.repository<Business>().AsQueryable().ForAccount(User, includeAdmin: true)
                .Select(business => business.Id);
            return base.ReadQuery().Where(row => ids.Contains(row.Order.BusinessId));
        }

        protected override IQueryable<ReturnOrder> WriteQuery() => ReadQuery();

        [Authorize(Roles = AppRoles.Admin)]
        public override Task<IActionResult> Delete(int id) => base.Delete(id);

        [Authorize(Roles = AppRoles.Admin)]
        public override Task<IActionResult> Update(int id, [FromBody] ReturnOrderRequestDto request) => base.Update(id, request);

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Merchant + "," + AppRoles.Employee + "," + AppRoles.Admin)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public Task<IActionResult> GetAllReturnOrdersByOrderId([FromBody] BaseSpecPrams<ReturnOrderDto> specParams, int orderId)
        {
            return ReadReturns(ReadQuery().Where(row => row.OrderId == orderId), specParams);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = OrderBusinessAccess.Readers)]
        public Task<IActionResult> GetBusinessReturns([FromBody] BaseSpecPrams<ReturnOrderDto> page,
            int? businessId, ReturnDeliveryStatus? status)
        {
            var query = ReadQuery();
            if (businessId.HasValue) query = query.Where(row => row.Order.BusinessId == businessId);
            if (status.HasValue) query = query.Where(row => row.DeliveryStatus == status);
            return ReadReturns(query, page);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Delivery)]
        public Task<IActionResult> GetCourierReturns([FromBody] BaseSpecPrams<ReturnOrderDto> page,
            bool? current, ReturnDeliveryStatus? status, DateOnly? from, DateOnly? to)
        {
            if (from.HasValue != to.HasValue || from > to)
                return Task.FromResult<IActionResult>(BadRequest(new { message = "اختار تاريخ بداية ونهاية صحيحين." }));

            var deliveryId = User.GetUserId();
            var query = _baseRepository.AsQueryable(row => deliveryId != null && row.DeliveryId == deliveryId);
            if (current == true)
                query = query.Where(row => row.DeliveryStatus == ReturnDeliveryStatus.OutForDelivery
                    || row.DeliveryStatus == ReturnDeliveryStatus.PickupInProgress);
            else if (current == false)
                query = query.Where(row => row.DeliveryStatus == ReturnDeliveryStatus.PickedUp
                    || row.DeliveryStatus == ReturnDeliveryStatus.Cancelled);
            if (status.HasValue) query = query.Where(row => row.DeliveryStatus == status);
            if (from is { } first && to is { } last)
            {
                var start = first.ToDateTime(TimeOnly.MinValue);
                var end = last.ToDateTime(TimeOnly.MaxValue);
                query = query.Where(row => row.CreateDate >= start && row.CreateDate <= end);
            }
            return ReadReturns(query, page);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin)]
        public Task<IActionResult> GetPendingDispatchReturns([FromBody] BaseSpecPrams<ReturnOrderDto> page) =>
            ReadReturns(_baseRepository.AsQueryable(row => row.DeliveryStatus == ReturnDeliveryStatus.Pending && row.DeliveryId == null), page);

        private async Task<IActionResult> ReadReturns(IQueryable<ReturnOrder> source, BaseSpecPrams<ReturnOrderDto> page)
        {
            if (page.ReadDto?.Id is int id) source = source.Where(row => row.Id == id);
            var count = await source.CountAsync();
            var query = source.AsNoTracking().OrderByDescending(row => row.Id).Select(row => new ReturnOrderDto
            {
                Id = row.Id, OrderId = row.OrderId, BusinessName = row.Order.Business.Name,
                CustomerName = row.Order.CustomerName, CustomerPhone = row.Order.CustomerPhone,
                AreaName = row.Order.Area.Name, ScheduledDeliveryDate = row.Order.ScheduledDeliveryDate, CreateDate = row.CreateDate,
                DeliveryStatus = row.DeliveryStatus, ReturnStatus = row.ReturnStatus, RefundAmount = row.RefundAmount,
                ExchangeAmount = row.ExchangeAmount, DeliveryPrice = row.DeliveryPrice,
                PaymentMethod = row.PaymentMethod, Payer = row.Payer, Reason = row.Reason,
                IsDriverCashDelivered = row.ReturnOrderFinancial != null && row.ReturnOrderFinancial.IsDriverCashDelivered,
                HasCustomerCash = row.DeliveryCashCollections.Any(entry => entry.Kind == DeliveryCashKind.CustomerCash)
            });
            var rows = await (page.isPagingEnabled ? query.Skip((page.pageIndex - 1) * page.pageSize).Take(page.pageSize) : query).ToListAsync();
            return Ok(new Pagination<ReturnOrderDto>(page.pageIndex, page.pageSize, rows.Count, rows, count));
        }
        #endregion

        #region Write
        [Authorize(Roles = AppRoles.Merchant)]
        public override async Task<IActionResult> Add([FromBody] ReturnOrderRequestDto request)
        {
            if (!Enum.IsDefined(request.Payer) || !Enum.IsDefined(request.PaymentMethod) || !Enum.IsDefined(request.ReturnStatus)
                || request.RefundAmount < 0 || request.ExchangeAmount < 0
                || (request.ReturnStatus != OrderReturnStatus.FullReturn &&
                    (request.ReturnItems.Count == 0 || request.ReturnItems.Any(item => string.IsNullOrWhiteSpace(item.ItemType)
                        || item.QuantityReturned <= 0 || !Enum.IsDefined(item.Sensitivity))))
                || (request.ReturnStatus == OrderReturnStatus.Exchange &&
                    (request.ExchangeItems.Count == 0 || request.ExchangeItems.Any(item => string.IsNullOrWhiteSpace(item.ItemType)
                        || item.Quantity <= 0 || !Enum.IsDefined(item.Sensitivity)))))
                return BadRequest(new ApiResponse<string>("راجع بنود المرتجع والمبالغ وطريقة الدفع.", false));

            var userId = User.GetUserId();
            var message = string.Empty;

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var fullReturn = request.ReturnStatus == OrderReturnStatus.FullReturn;
            var order = await _orderReposirtory.AsQueryable(x => x.Id == request.OrderId && x.Business.MerchantId == userId)
                .AsNoTracking()
                .Select(x => new
                {
                    x.Business.Merchant.FreeReturnRetries,
                    x.DeliveryStatus,
                    x.DeliveryPrice,
                    x.OrderPrice,
                    HasOpenReturn = x.ReturnOrders.Any(item => item.DeliveryStatus == ReturnDeliveryStatus.Pending ||
                        item.DeliveryStatus == ReturnDeliveryStatus.OutForDelivery ||
                        item.DeliveryStatus == ReturnDeliveryStatus.PickupInProgress),
                    UsedFreeReturns = x.ReturnOrders.Count(item => item.Payer == Payer.Free),
                    ReturnItems = x.Items.Select(item => new ReturnOrderItem
                    {
                        ItemType = item.ItemType,
                        QuantityReturned = item.Quantity,
                        Sensitivity = item.Sensitivity
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (order == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {request.OrderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (order.DeliveryStatus != DeliveryStatus.Delivered)
            {
                message = _localization[JsonKey.OrderNotDelivered];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            if (order.HasOpenReturn)
            {
                message = _localization[JsonKey.ExistingPendingReturnOrder];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            var previousReturns = await _baseRepository.AsQueryable(row => row.OrderId == request.OrderId
                    && row.DeliveryStatus == ReturnDeliveryStatus.PickedUp).AsNoTracking()
                .Select(row => new { row.RefundAmount,
                    Items = row.ReturnItems.Select(item => new { item.ItemType, item.Sensitivity, item.QuantityReturned }).ToList() })
                .ToListAsync();
            var pickedItems = fullReturn ? order.ReturnItems.Select(item => (item.ItemType, item.Sensitivity, item.QuantityReturned))
                : request.ReturnItems.Select(item => (item.ItemType, item.Sensitivity, item.QuantityReturned));
            foreach (var group in pickedItems.GroupBy(item => (item.ItemType, item.Sensitivity)))
            {
                var originalQuantity = order.ReturnItems.Where(item => (item.ItemType, item.Sensitivity) == group.Key)
                    .Sum(item => (long)item.QuantityReturned);
                var returnedQuantity = previousReturns.SelectMany(row => row.Items)
                    .Where(item => (item.ItemType, item.Sensitivity) == group.Key).Sum(item => (long)item.QuantityReturned);
                if (group.Sum(item => (long)item.QuantityReturned) > originalQuantity - returnedQuantity)
                    return BadRequest(new ApiResponse<string>("الكمية المطلوبة أكبر من الكمية المتبقية في الطلب.", false));
            }
            if ((fullReturn ? order.OrderPrice : request.RefundAmount) > order.OrderPrice - previousReturns.Sum(row => row.RefundAmount))
                return BadRequest(new ApiResponse<string>("مبلغ الاسترداد أكبر من القيمة المتبقية للطلب.", false));

            var returnOrder = request.Adapt<ReturnOrder>();
            returnOrder.DeliveryStatus = ReturnDeliveryStatus.Pending;

            if (request.Payer == Payer.Free)
            {
                if (order.UsedFreeReturns >= order.FreeReturnRetries)
                {
                    message = _localization[JsonKey.FreeReturnLimitReached];
                    return StatusCode(400, new ApiResponse<string>(message, false));
                }

                returnOrder.DeliveryPrice = 0;
            }
            else
                returnOrder.DeliveryPrice = order.DeliveryPrice;

            PopulateReturnOrderItems(request, order.ReturnItems, order.OrderPrice, returnOrder);

            returnOrder.StatusHistory.Add(new ReturnOrderStatusHistory
            {
                Status = ReturnDeliveryStatus.Pending,
                Notes = Notes.Return.ReturnOrderCreated
            });

            returnOrder.ReturnOrderFinancial = new ReturnOrderFinancial();

            await _baseRepository.AddAsync(returnOrder);
            try
            {
                await _unitOfWork.Complete();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 1205 })
            {
                return Conflict(new ApiResponse<string>("بيانات المرتجعات اتغيّرت أثناء الحفظ. حدّث الطلب وحاول تاني.", false));
            }

            message = string.Format(_localization[JsonKey.AddSucess], $"ReturnOrder: {returnOrder.Id}");
            return StatusCode(200, new ApiResponse<string>(message, true));
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> AssignOrderToReturn([FromBody] AssignReturnDto request)
        {
            var result = await _orderService.AssignOrderToReturnAsync(request);
            return StatusCode(result.StatusCode, result);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Delivery)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> UpdateReturnOrderStatus([FromQuery] UpdateReturnOrderStatusDto dto)
        {
            var userId = User.GetUserId();
            var result = await _orderService.UpdateReturnOrderStatusAsync(dto, userId!.Value);
            return StatusCode(result.StatusCode, result);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Delivery)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> ConfirmDriverCashDeliveryForReturn([FromQuery] int orderId)
        {
            var userId = User.GetUserId();
            var message = string.Empty;

            var returnOrder = await _baseRepository.AsQueryable()
                .Include(o => o.ReturnOrderFinancial)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.DeliveryId == userId);

            if (returnOrder == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {orderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (returnOrder.DeliveryStatus != ReturnDeliveryStatus.PickedUp)
            {
                message = _localization[JsonKey.CannotUpdatePaymentStatus];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            if (returnOrder.ReturnOrderFinancial.IsDriverCashDelivered == true)
            {
                message = _localization[JsonKey.PaymentStatusAlreadySet];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            returnOrder.ReturnOrderFinancial.IsDriverCashDelivered = true;
            returnOrder.ReturnOrderFinancial.DriverCashDeliveryDate = DateTime.Now;

            returnOrder.StatusHistory.Add(new ReturnOrderStatusHistory
            {
                DeliveryId = userId,
                Status = returnOrder.DeliveryStatus,
                Notes = Notes.Payments.DriverCashDelivered
            });

            return await SavePaymentStatusAsync(JsonKey.DriverDeliveredMoney);
        }


        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> UpdateReturnOrderPaymentStatus([FromQuery] int orderId)
        {
            var userId = User.GetUserId();
            var message = string.Empty;

            var returnOrder = await _baseRepository.AsQueryable()
                .Include(o => o.ReturnOrderFinancial)
                .FirstOrDefaultAsync(o => o.Id == orderId);
            if (returnOrder == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {orderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (returnOrder.DeliveryStatus != ReturnDeliveryStatus.PickedUp)
            {
                message = _localization[JsonKey.CannotUpdatePaymentStatus];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            if (returnOrder.ReturnOrderFinancial.IsPaidToCompany == true)
            {
                message = _localization[JsonKey.PaymentStatusAlreadySet];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            if (!returnOrder.ReturnOrderFinancial.IsDriverCashDelivered)
                return BadRequest(new ApiResponse<string>(_localization[JsonKey.CannotUpdatePaymentStatus], false, 400));

            if (returnOrder.DeliveryId is int deliveryId)
                await _settlementService.StageDriverCashHandoverAsync(deliveryId, orderId: null, returnOrderId: returnOrder.Id);

            returnOrder.ReturnOrderFinancial.IsPaidToCompany = true;
            returnOrder.ReturnOrderFinancial.PaidToCompanyDate = DateTime.Now;
            returnOrder.StatusHistory.Add(new ReturnOrderStatusHistory
            {
                Status = returnOrder.DeliveryStatus,
                Notes = Notes.Payments.OrderPaid,
            });
            return await SavePaymentStatusAsync(JsonKey.PaymentReceived);
        }

        private async Task<IActionResult> SavePaymentStatusAsync(string messageKey)
        {
            try
            {
                await _unitOfWork.Complete();
                return Ok(new ApiResponse<string>(_localization[messageKey]));
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new ApiResponse<string>("تغيّرت حالة الدفع أثناء الحفظ. حدّث البيانات وحاول مرة أخرى.", false, 409));
            }
        }
        #endregion

        #region Private Method
        private static void PopulateReturnOrderItems(ReturnOrderRequestDto request, List<ReturnOrderItem> originalItems,
            decimal orderPrice, ReturnOrder returnOrder)
        {
            if (request.ReturnStatus == OrderReturnStatus.FullReturn)
            {
                returnOrder.ReturnItems = originalItems;
                returnOrder.RefundAmount = orderPrice;
                returnOrder.ExchangeAmount = 0;
                return;
            }

            returnOrder.ReturnItems = request.ReturnItems.Adapt<List<ReturnOrderItem>>();
            if (request.ReturnStatus == OrderReturnStatus.Exchange)
                returnOrder.ExchangeItems = request.ExchangeItems.Adapt<List<ReturnExchangeItem>>();
            else
                returnOrder.ExchangeAmount = 0m;
        }
        #endregion
    }
}
