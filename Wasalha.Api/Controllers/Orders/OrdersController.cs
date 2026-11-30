
using Microsoft.AspNetCore.Authorization;
using System.Linq.Expressions;

namespace Wasalha.Api.Controllers.Orders
{
    public class OrdersController : BaseApiController<Order, OrderDto, OrderRequestDto>
    {
        #region Proprites
        public readonly IOrderService _orderService;
        private readonly IBaseRepository<Business> _businessRepository;
        private readonly IBaseRepository<Area> _areaRepository;
        private readonly IBaseRepository<User> _userRepository;
        private readonly IBaseRepository<OrderFinancial> _orderFinancialRepository;
        private readonly SettlementService _settlementService;
        public OrdersController(IServiceProvider _serviceProvider, IStringLocalizer<Order> localization, IBaseRepository<Business> businessRepository, IBaseRepository<Area> areaRepository, IBaseRepository<User> userRepository, IBaseRepository<OrderFinancial> orderFinancialRepository, IOrderService orderService, SettlementService settlementService) : base(_serviceProvider, localization)
        {
            _businessRepository = businessRepository;
            _areaRepository = areaRepository;
            _userRepository = userRepository;
            _orderFinancialRepository = orderFinancialRepository;
            _orderService = orderService;
            _settlementService = settlementService;
        }
        #endregion

        #region Read
        private static readonly Expression<Func<Order, OrderTrackingDto>> TrackingSummary = order => new OrderTrackingDto
        {
            Id = order.Id,
            BusinessName = order.Business.Name,
            CustomerName = order.CustomerName,
            CustomerPhone = order.CustomerPhone,
            AreaName = order.Area.Name,
            DeliveryName = order.Delivery != null ? order.Delivery.Name : null,
            DeliveryStatus = order.DeliveryStatus,
            ScheduledDeliveryDate = order.ScheduledDeliveryDate,
            CreatedAt = order.CreateDate
        };

        protected override IQueryable<Order> ReadQuery()
        {
            var ids = _unitOfWork.repository<Business>().AsQueryable().ForAccount(User, includeAdmin: true)
                .Select(business => business.Id);
            return base.ReadQuery().Where(row => ids.Contains(row.BusinessId));
        }

        protected override IQueryable<Order> WriteQuery() => ReadQuery();

        private static readonly Lazy<TypeAdapterConfig> OperationalReadMapping = new(() =>
            TypeAdapterConfig.GlobalSettings.Fork(config =>
                config.ForType<Order, OrderDto>().Ignore(dto => dto.OrderFinancial)));

        protected override IQueryable<OrderDto> ProjectRead(IQueryable<Order> records) =>
            User.IsInRole(AppRoles.Employee) && !User.IsInRole(AppRoles.Merchant) && !User.IsInRole(AppRoles.Admin)
                ? records.AsNoTracking().ProjectToType<OrderDto>(OperationalReadMapping.Value)
                : base.ProjectRead(records);

        [Authorize(Roles = OrderBusinessAccess.Managers)]
        public override Task<IActionResult> Delete(int id) => base.Delete(id);

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> GetTrackingOrders([FromBody] BaseSpecPrams<OrderTrackingDto> page,
            [FromQuery] string? search, [FromQuery] DeliveryStatus? status)
        {
            var query = _baseRepository.AsQueryable().AsNoTracking();
            if (status is { } selectedStatus) query = query.Where(row => row.DeliveryStatus == selectedStatus);
            var term = search?.Trim();
            if (!string.IsNullOrEmpty(term))
            {
                int? orderId = int.TryParse(term.TrimStart('#'), out var id) ? id : null;
                query = query.Where(row => (orderId != null && row.Id == orderId)
                    || row.CustomerName.Contains(term) || row.CustomerPhone.Contains(term)
                    || row.Business.Name.Contains(term) || row.Area.Name.Contains(term));
            }
            var count = await query.CountAsync();
            var data = await query.OrderByDescending(row => row.Id).Skip((page.pageIndex - 1) * page.pageSize)
                .Take(page.pageSize).Select(TrackingSummary).ToListAsync();
            return Ok(new Pagination<OrderTrackingDto>(page.pageIndex, page.pageSize, data.Count, data, count));
        }

        [HttpGet("[action]/{orderId:int}")]
        [Authorize(Roles = OrderBusinessAccess.Readers)]
        public async Task<IActionResult> GetOrderTracking(int orderId)
        {
            var orders = ReadQuery().Where(row => row.Id == orderId).AsNoTracking();
            var order = await orders.Select(TrackingSummary).SingleOrDefaultAsync();
            if (order is null) return NotFound(new { message = "الطلب غير متاح لحسابك." });

            var history = await orders.SelectMany(row => row.StatusHistory)
                .Select(entry => new OrderTrackingEvent(entry.Id, entry.CreateDate, (int)entry.Status, entry.Note,
                    entry.Reason, entry.CreatedBy != null ? entry.CreatedBy.Name : null,
                    entry.Delivery != null ? entry.Delivery.Name : null, null)).ToListAsync();
            var returns = orders.SelectMany(row => row.ReturnOrders);
            var returnHistory = await returns.SelectMany(row => row.StatusHistory)
                .Select(entry => new OrderTrackingEvent(entry.Id, entry.CreateDate, (int)entry.Status, entry.Notes,
                    null, entry.CreatedBy != null ? entry.CreatedBy.Name : null,
                    entry.Delivery != null ? entry.Delivery.Name : null, entry.ReturnOrderId)).ToListAsync();
            var attempts = await orders.SelectMany(row => row.DeliveryAttempts)
                .Select(entry => new OrderTrackingAttempt(entry.Id, entry.AttemptNumber, entry.AttemptDate,
                    entry.Delivery != null ? entry.Delivery.Name : null, entry.FailureReason, entry.IsFree, null)).ToListAsync();
            var returnAttempts = await returns.SelectMany(row => row.ReturnAttempts)
                .Select(entry => new OrderTrackingAttempt(entry.Id, entry.AttemptNumber, entry.AttemptDate,
                    entry.Delivery != null ? entry.Delivery.Name : null, entry.FailureReason, entry.IsFree, entry.ReturnOrderId)).ToListAsync();

            return Ok(new
            {
                Order = order,
                History = history.Concat(returnHistory).OrderBy(entry => entry.Date).ThenBy(entry => entry.ReturnId).ThenBy(entry => entry.Id),
                Attempts = attempts.Concat(returnAttempts).OrderBy(entry => entry.Date).ThenBy(entry => entry.ReturnId).ThenBy(entry => entry.Id)
            });
        }

        [Authorize(Roles = OrderBusinessAccess.Readers)]
        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllOrdersByBusinessId([FromBody] BaseSpecPrams<OrderDto> specParams, int businessId)
        {
            if (!await _businessRepository.AsQueryable().ForAccount(User, includeAdmin: true)
                .AnyAsync(business => business.Id == businessId))
                return NotFound();

            return await GetPageAsync(ReadQuery().Where(row => row.BusinessId == businessId), specParams);
        }

        [Authorize(Roles = OrderBusinessAccess.Readers)]
        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public Task<IActionResult> GetAllOrdersByMerchantId([FromBody] BaseSpecPrams<OrderDto> specParams, int? merchantId,
            int? businessId)
        {
            var currentUser = User.GetUserId();
            if (User.IsInRole(AppRoles.Merchant))
                merchantId = currentUser;

            return GetPageAsync(ReadQuery().Where(row => (merchantId == null || row.Business.MerchantId == merchantId)
                && (businessId == null || row.BusinessId == businessId)), specParams);
        }

        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Delivery)]
        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public Task<IActionResult> GetAllOrdersByDeliveryId([FromBody] BaseSpecPrams<OrderDto> specParams, int? deliveryId)
        {
            if (User.IsInRole(AppRoles.Delivery))
                deliveryId = User.GetUserId();

            return GetDeliveryOrders(_baseRepository.AsQueryable(x => x.DeliveryId == deliveryId), specParams);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Delivery)]
        public Task<IActionResult> GetAssignedOrders([FromBody] BaseSpecPrams<OrderDto> specParams,
            [FromQuery] bool current = false, [FromQuery] DeliveryStatus? status = null,
            [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, [FromQuery] bool previous = false)
        {
            if (from > to)
                return Task.FromResult<IActionResult>(BadRequest(new { message = "تاريخ البداية لازم يسبق تاريخ النهاية أو يساويه." }));

            var deliveryId = User.GetUserId();
            var orders = CourierOrders(deliveryId);
            if (current)
                orders = orders.Where(x => x.DeliveryStatus == DeliveryStatus.Pending
                    || x.DeliveryStatus == DeliveryStatus.OutForDelivery || x.DeliveryStatus == DeliveryStatus.InProgress);
            else if (previous)
                orders = orders.Where(x => x.DeliveryStatus == DeliveryStatus.Delivered
                    || x.DeliveryStatus == DeliveryStatus.ReturnedToMerchant || x.DeliveryStatus == DeliveryStatus.Cancelled);
            if (status is { } selectedStatus)
                orders = orders.Where(x => x.DeliveryStatus == selectedStatus);
            if (from is { } firstDay)
            {
                var start = firstDay.ToDateTime(TimeOnly.MinValue);
                orders = orders.Where(x => x.CreateDate >= start);
            }
            if (to is { } lastDay)
            {
                var end = lastDay.ToDateTime(TimeOnly.MaxValue);
                orders = orders.Where(x => x.CreateDate <= end);
            }

            return GetDeliveryOrders(orders, specParams);
        }

        private async Task<IActionResult> GetDeliveryOrders(IQueryable<Order> orders, BaseSpecPrams<OrderDto> specParams)
        {
            var mapping = User.IsInRole(AppRoles.Admin) ? TypeAdapterConfig.GlobalSettings : OperationalReadMapping.Value;
            var query = orders
                                        .AsNoTracking()
                                        .ProjectToType<OrderDto>(mapping)
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<OrderDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<OrderDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }

        private IQueryable<Order> CourierOrders(int? deliveryId) => _baseRepository.AsQueryable(order =>
            deliveryId != null && (order.DeliveryId == deliveryId || (order.DeliveryStatus == DeliveryStatus.ReturnedToMerchant
                && order.StatusHistory.Any(entry => entry.DeliveryId == deliveryId &&
                    entry.Status == DeliveryStatus.ReturnedToMerchant))));

        [HttpGet("[action]/{orderId:int}")]
        [Authorize(Roles = AppRoles.Delivery)]
        public async Task<IActionResult> GetCourierOrder(int orderId)
        {
            var deliveryId = User.GetUserId();
            var order = await CourierOrders(deliveryId).Where(order => order.Id == orderId).AsNoTracking()
                .Select(order => new {
                    order.Id, BusinessName = order.Business.Name, AreaName = order.Area.Name,
                    order.CustomerName, order.CustomerPhone, order.ScheduledDeliveryDate, order.DeliveryStatus,
                    order.PaymentMethod, order.OrderPrice, order.DeliveryPrice,
                    IsDriverCashDelivered = order.OrderFinancial != null && order.OrderFinancial.IsDriverCashDelivered,
                    LatestAttempt = order.DeliveryAttempts.OrderByDescending(attempt => attempt.AttemptNumber)
                        .Select(attempt => new { attempt.DeliveryPrice, attempt.Payer, attempt.IsFree }).FirstOrDefault(),
                    Cash = order.DeliveryCashCollections.Where(entry => entry.DeliveryId == deliveryId
                        && entry.Kind == DeliveryCashKind.CustomerCash).Select(entry => entry.AmountCollected).ToList()
                }).FirstOrDefaultAsync();
            if (order is null) return NotFound(new { message = "الطلب غير متاح لحسابك." });

            var attempt = order.LatestAttempt;
            var customerPaysFee = attempt is null ? order.PaymentMethod != PaymentMethod.Online
                : !attempt.IsFree && attempt.Payer == Payer.Customer;
            var cashDue = (order.PaymentMethod == PaymentMethod.CashTotalToDelivery ? order.OrderPrice : 0m)
                + (customerPaysFee ? attempt?.DeliveryPrice ?? order.DeliveryPrice : 0m);

            return Ok(new {
                order.Id, order.BusinessName, order.AreaName, order.CustomerName, order.CustomerPhone,
                order.ScheduledDeliveryDate, order.DeliveryStatus, order.PaymentMethod, order.OrderPrice,
                DeliveryPrice = attempt?.DeliveryPrice ?? order.DeliveryPrice,
                CashDue = order.DeliveryStatus == DeliveryStatus.Delivered ? order.Cash.Sum() : cashDue,
                order.IsDriverCashDelivered
            });
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> GetPendingDispatchOrders([FromBody] BaseSpecPrams<DispatchOrderDto> page)
        {
            var orders = PendingDispatchOrders().AsNoTracking();
            var count = await orders.CountAsync();
            var rows = await orders.OrderByDescending(order => order.Id)
                .Skip((page.pageIndex - 1) * page.pageSize).Take(page.pageSize)
                .Select(order => new DispatchOrderDto
                {
                    Id = order.Id,
                    BusinessName = order.Business.Name,
                    AreaName = order.Area.Name,
                    CustomerName = order.CustomerName,
                    ScheduledDeliveryDate = order.ScheduledDeliveryDate
                }).ToListAsync();
            return Ok(new Pagination<DispatchOrderDto>(page.pageIndex, page.pageSize, rows.Count, rows, count));
        }

        [HttpGet("[action]/{orderId:int}")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> GetDispatchCouriers(int orderId)
        {
            var areaId = await PendingDispatchOrders().AsNoTracking()
                .Where(order => order.Id == orderId)
                .Select(order => (int?)order.AreaId).FirstOrDefaultAsync();
            if (areaId is null)
                return NotFound(new { message = "الطلب لم يعد في انتظار الإسناد." });

            return await DispatchCouriers(areaId.Value);
        }

        [HttpGet("[action]/{returnId:int}")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> GetReturnDispatchCouriers(int returnId)
        {
            var areaId = await _unitOfWork.repository<ReturnOrder>().AsQueryable(row => row.Id == returnId
                    && row.DeliveryStatus == ReturnDeliveryStatus.Pending && row.DeliveryId == null)
                .AsNoTracking().Select(row => (int?)row.Order.AreaId).FirstOrDefaultAsync();
            if (areaId is null)
                return NotFound(new { message = "المرتجع لم يعد في انتظار الإسناد." });

            return await DispatchCouriers(areaId.Value);
        }

        private async Task<IActionResult> DispatchCouriers(int areaId)
        {
            var couriers = await _userRepository.AsQueryable(user =>
                    user.UserRoles.Any(role => role.Role.Name == AppRoles.Delivery)
                    && user.DeliveryAreaAssignments.Any(link => link.AreaId == areaId))
                .AsNoTracking().OrderBy(user => user.Name).ThenBy(user => user.Id)
                .Select(user => new { user.Id, user.Name, user.Latitude, user.Longitude }).ToListAsync();
            return Ok(couriers);
        }

        private IQueryable<Order> PendingDispatchOrders() => _baseRepository.AsQueryable(
            order => order.DeliveryStatus == DeliveryStatus.Pending && order.DeliveryId == null);

        [Authorize(Roles = OrderBusinessAccess.Readers)]
        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllOrderStatusHistoryByOrderId(int orderId, [FromBody] BaseSpecPrams<OrderStatusHistoryDto> specParams)
        {
            var orders = ReadQuery().Where(order => order.Id == orderId);
            if (!await orders.AnyAsync())
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {orderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            var query = orders.SelectMany(order => order.StatusHistory)
                                        .AsNoTracking()
                                        .ProjectToType<OrderStatusHistoryDto>()
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<OrderStatusHistoryDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<OrderStatusHistoryDto>(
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
        [Authorize(Roles = OrderBusinessAccess.Creators)]
        public override async Task<IActionResult> Add([FromBody] OrderRequestDto request)
        {
            if (!await _businessRepository.AsQueryable().ForAccount(User).AnyAsync(b => b.Id == request.BusinessId))
                return NotFound(new ApiResponse<string>("النشاط غير متاح لحسابك.", false));

            var message = string.Empty;
            var area = await _areaRepository.AsQueryable(a => a.Id == request.AreaId)
                .AsNoTracking()
                .Select(a => new { a.DeliveryPrice })
                .FirstOrDefaultAsync();

            if (area == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"AreaId: {request.AreaId}");
                return StatusCode(404, new ApiResponse<string>(message));
            }

            var order = request.Adapt<Order>();
            order.AreaId = request.AreaId;
            order.DeliveryPrice = area.DeliveryPrice;

            order.DeliveryStatus = DeliveryStatus.Pending;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                Status = DeliveryStatus.Pending,
                Note = Notes.Delivery.AddedOrder,
            });

            order.OrderFinancial = new OrderFinancial();

            await _baseRepository.AddAsync(order);
            await _unitOfWork.Complete();

            message = string.Format(_localization[JsonKey.AddSucess], $"OrderId: {order.Id}");
            return StatusCode(200, new ApiResponse<string>(message));
        }

        [Authorize(Roles = OrderBusinessAccess.Managers)]
        public override async Task<IActionResult> Update(int id, [FromBody] OrderRequestDto request)
        {
            var message = string.Empty;
            var order = await WriteQuery()
                    .Include(o => o.Area)
                    .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (request.BusinessId != order.BusinessId)
                return BadRequest(new ApiResponse<string>("لا يمكن تغيير نشاط الطلب بعد إنشائه.", false));

            if (order.DeliveryStatus != DeliveryStatus.Pending)
            {
                message = string.Format(_localization[JsonKey.ConnotUpdate], id);
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            if (request.AreaId != order.AreaId)
            {
                var area = await _areaRepository.GetAsync(a => a.Id == request.AreaId);
                if (area == null)
                {
                    message = string.Format(_localization[JsonKey.NotFound], $"AreaId: {request.AreaId}");
                    return StatusCode(404, new ApiResponse<string>(message, false));
                }
                order.AreaId = request.AreaId;
                order.DeliveryPrice = area.DeliveryPrice;
            }

            order.StatusHistory.Add(new OrderStatusHistory
            {
                Status = DeliveryStatus.Pending,
                Note = Notes.Delivery.UpdatedOrder
            });

            return await base.Update(id, request);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> AssignOrderToDelivery([FromBody] AssignDeliveryDto request)
        {
            var result = await _orderService.AssignOrderToDeliveryAsync(request);
            return StatusCode(result.StatusCode, result);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Delivery)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> UpdateOrderStatus([FromQuery] UpdateOrderStatusDto dto)
        {
            var userId = User.GetUserId();
            var result = await _orderService.UpdateOrderStatusAsync(dto, userId!.Value);
            return StatusCode(result.StatusCode, result);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Delivery)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> ConfirmDriverCashDelivery([FromQuery] int orderId)
        {
            var userId = User.GetUserId();
            var message = string.Empty;

            var order = await _baseRepository.AsQueryable()
                .Include(o => o.OrderFinancial)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.DeliveryId == userId);

            if (order == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {orderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            // لازم الأوردر يكون Delivered
            if (order.DeliveryStatus != DeliveryStatus.Delivered)
            {
                message = _localization[JsonKey.CannotUpdatePaymentStatus];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            // لو الفلاج متعلم عليه خلاص
            if (order.OrderFinancial.IsDriverCashDelivered == true)
            {
                message = _localization[JsonKey.PaymentStatusAlreadySet];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            // تحديث حالة تسليم الكاش
            order.OrderFinancial.IsDriverCashDelivered = true;
            order.OrderFinancial.DriverCashDeliveryDate = DateTime.Now;

            // حفظ في الـStatusHistory للتوثيق
            order.StatusHistory.Add(new OrderStatusHistory
            {
                DeliveryId = userId,
                Status = order.DeliveryStatus,
                Note = Notes.Payments.DriverCashDelivered,
            });

            return await SavePaymentStatusAsync(JsonKey.DriverDeliveredMoney);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Accountant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> UpdateOrderPaymentStatus([FromQuery] int orderId)
        {
            var userId = User.GetUserId();
            var message = string.Empty;

            var order = await _baseRepository.AsQueryable()
                .Include(o => o.OrderFinancial)
                .FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {orderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (order.DeliveryStatus != DeliveryStatus.Delivered)
            {
                message = _localization[JsonKey.CannotUpdatePaymentStatus];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            if (order.OrderFinancial.IsCompanyPaid == true)
            {
                message = _localization[JsonKey.PaymentStatusAlreadySet];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            if (!order.OrderFinancial.IsDriverCashDelivered)
                return BadRequest(new ApiResponse<string>(_localization[JsonKey.CannotUpdatePaymentStatus], false, 400));

            if (order.DeliveryId is int deliveryId)
                await _settlementService.StageDriverCashHandoverAsync(deliveryId, order.Id, returnOrderId: null);

            order.OrderFinancial.IsCompanyPaid = true;
            order.OrderFinancial.CompanyPaymentDate = DateTime.Now;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                Status = order.DeliveryStatus,
                Note = Notes.Payments.AccountantReceived,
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
    }
}
