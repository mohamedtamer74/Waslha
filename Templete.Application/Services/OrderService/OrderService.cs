using Templete.Domain.Consts;

namespace Templete.Application.Services
{
    public class OrderService : IOrderService
    {
        #region Proprites
        private readonly IBaseRepository<Order> _orderRepository;
        private readonly IBaseRepository<ReturnOrder> _returnOrderRepository;
        private readonly IBaseRepository<User> _userRepository;
        private readonly IOrderStatusService _orderStatusService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IStringLocalizer _localization;

        public OrderService(
            IBaseRepository<Order> orderRepository,
            IBaseRepository<User> userRepository,
            IUnitOfWork unitOfWork,
            IStringLocalizer<OrderService> localization,
            IBaseRepository<ReturnOrder> returnOrderRepository,
            IOrderStatusService orderStatusService)
        {
            _orderRepository = orderRepository;
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _localization = localization;
            _returnOrderRepository = returnOrderRepository;
            _orderStatusService = orderStatusService;
        }
        #endregion

        #region Order
        public async Task<ApiResponse<string>> AssignOrderToDeliveryAsync(AssignDeliveryDto request)
        {
            var order = await _orderRepository.AsQueryable()
               .Include(o => o.DeliveryAttempts.OrderByDescending(attempt => attempt.AttemptNumber).Take(1))
               .FirstOrDefaultAsync(o => o.Id == request.OrderId);

            if (order == null)
            {
                var msg = string.Format(_localization[JsonKey.NotFound], $"OrderId: {request.OrderId}");
                return new ApiResponse<string>(msg, false, 404);
            }

            if (order.DeliveryStatus != DeliveryStatus.Pending || order.DeliveryId is not null)
            {
                var msg = string.Format(_localization[JsonKey.CannotAssignOrder], request.OrderId);
                return new ApiResponse<string>(msg, false, 400);
            }

            var delivery = await _userRepository.AsQueryable(u => u.Id == request.DeliveryId && u.UserRoles.Any(ur => ur.Role.Name == AppRoles.Delivery))
                .AsNoTracking()
                .Select(u => new { u.Name, CoversArea = u.DeliveryAreaAssignments.Any(link => link.AreaId == order.AreaId) })
                .FirstOrDefaultAsync();

            if (delivery == null)
            {
                var msg = string.Format(_localization[JsonKey.NotFound], $"DeliveryId: {request.DeliveryId}");
                return new ApiResponse<string>(msg, false, 404);
            }

            if (!delivery.CoversArea)
                return new ApiResponse<string>("المندوب مش مسند لمنطقة توصيل الطلب.", false, 400);

            if (order.OriginalDeliveryId == null)
                order.OriginalDeliveryId = request.DeliveryId;

            var latestAttempt = order.DeliveryAttempts.MaxBy(a => a.AttemptNumber);
            if (latestAttempt != null)
                latestAttempt.DeliveryId = request.DeliveryId;

            order.DeliveryId = request.DeliveryId;
            order.DeliveryStatus = DeliveryStatus.OutForDelivery;

            order.StatusHistory.Add(new OrderStatusHistory
            {
                Status = DeliveryStatus.OutForDelivery,
                DeliveryId = request.DeliveryId,
                Note = Notes.Admin.AssignedManually(delivery.Name)
            });

            var message = _localization[JsonKey.AssignOrderToDriver];
            return await SaveStatusAsync(new ApiResponse<string>(message, true, 200));
        }

        public async Task<ApiResponse<string>> UpdateOrderStatusAsync(UpdateOrderStatusDto dto, int deliveryId)
        {
            var delivery = await GetDeliveryPaymentProfileAsync(deliveryId);

            if (delivery == null)
            {
                var msg = string.Format(_localization[JsonKey.NotFound], $"DeliveryId: {deliveryId}");
                return new ApiResponse<string>(msg, false, 404);
            }

            var details = await _orderRepository.AsQueryable(o => o.Id == dto.OrderId && o.DeliveryId == deliveryId)
                .Include(o => o.OrderFinancial)
                .Include(o => o.DeliveryAttempts.OrderByDescending(attempt => attempt.AttemptNumber).Take(1))
                .Select(o => new { Order = o, o.Business.MerchantId })
                .FirstOrDefaultAsync();

            if (details == null)
            {
                var msg = string.Format(_localization[JsonKey.NotFound], $"OrderId: {dto.OrderId}");
                return new ApiResponse<string>(msg, false, 404);
            }

            var response = await _orderStatusService.HandleDeliveryActionAsync(details.Order, dto, delivery, details.MerchantId);
            return response.Success ? await SaveStatusAsync(response) : response;
        }
        #endregion

        #region Return Order
        public async Task<ApiResponse<string>> AssignOrderToReturnAsync(AssignReturnDto request)
        {
            var message = string.Empty;
            var returnOrder = await _returnOrderRepository.AsQueryable()
                .Include(o => o.Order)
                .Include(o => o.ReturnAttempts.OrderByDescending(attempt => attempt.AttemptNumber).Take(1))
                .FirstOrDefaultAsync(o => o.Id == request.OrderReturnId);

            if (returnOrder == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"ReturnOrderId: {request.OrderReturnId}");
                return new ApiResponse<string>(message, false, 404);
            }

            if (returnOrder.DeliveryStatus != ReturnDeliveryStatus.Pending || returnOrder.DeliveryId is not null)
                return new ApiResponse<string>(string.Format(_localization[JsonKey.CannotAssignOrder], returnOrder.Id), false, 400);

            var delivery = await _userRepository.AsQueryable(u => u.Id == request.DeliveryId && u.UserRoles.Any(ur => ur.Role.Name == AppRoles.Delivery))
                .AsNoTracking()
                .Select(u => new { u.Name, CoversArea = u.DeliveryAreaAssignments.Any(link => link.AreaId == returnOrder.Order.AreaId) })
                .FirstOrDefaultAsync();

            if (delivery == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"DeliveryId: {request.DeliveryId}");
                return new ApiResponse<string>(message, false, 404);
            }

            if (!delivery.CoversArea)
                return new ApiResponse<string>("المندوب مش مسند لمنطقة المرتجع.", false, 400);

            returnOrder.DeliveryId = request.DeliveryId;
            returnOrder.DeliveryStatus = ReturnDeliveryStatus.OutForDelivery;

            if (returnOrder.OriginalDeliveryId == null)
                returnOrder.OriginalDeliveryId = request.DeliveryId;

            var attempt = returnOrder.ReturnAttempts.MaxBy(a => a.AttemptNumber);
            if (attempt != null)
                attempt.DeliveryId = request.DeliveryId;


            returnOrder.StatusHistory.Add(new ReturnOrderStatusHistory
            {
                Status = ReturnDeliveryStatus.OutForDelivery,
                DeliveryId = request.DeliveryId,
                Notes = Notes.Admin.AssignedManually(delivery.Name),
            });
            message = _localization[JsonKey.AssignOrderToDriver];
            return await SaveStatusAsync(new ApiResponse<string>(message, true, 200));
        }

        public async Task<ApiResponse<string>> UpdateReturnOrderStatusAsync(UpdateReturnOrderStatusDto dto, int deliveryId)
        {
            var delivery = await GetDeliveryPaymentProfileAsync(deliveryId);

            if (delivery == null)
            {
                var msg = string.Format(_localization[JsonKey.NotFound], $"DeliveryId: {deliveryId}");
                return new ApiResponse<string>(msg, false, 404);
            }

            var details = await _returnOrderRepository.AsQueryable(o => o.Id == dto.ReturnOrderId && o.DeliveryId == deliveryId)
                .Include(o => o.ReturnOrderFinancial)
                .Include(o => o.ReturnAttempts.OrderByDescending(attempt => attempt.AttemptNumber).Take(1))
                .Select(o => new { ReturnOrder = o, o.Order.Business.MerchantId, OriginalDeliveryPrice = o.Order.DeliveryPrice })
                .FirstOrDefaultAsync();

            if (details == null)
            {
                var msg = string.Format(_localization[JsonKey.NotFound], $"ReturnOrderId: {dto.ReturnOrderId}");
                return new ApiResponse<string>(msg, false, 404);
            }

            var response = await _orderStatusService.HandleReturnActionAsync(
                details.ReturnOrder, dto, delivery, details.MerchantId, details.OriginalDeliveryPrice);
            return response.Success ? await SaveStatusAsync(response) : response;
        }
        #endregion

        private Task<DeliveryPaymentProfile?> GetDeliveryPaymentProfileAsync(int deliveryId) =>
            _userRepository.AsQueryable(u => u.Id == deliveryId && u.UserRoles.Any(ur => ur.Role.Name == AppRoles.Delivery))
                .AsNoTracking()
                .Select(u => new DeliveryPaymentProfile(u.Id, u.DeliveryEarningMethod, u.DeliveryEarningPerOrder))
                .FirstOrDefaultAsync();

        private async Task<ApiResponse<string>> SaveStatusAsync(ApiResponse<string> response)
        {
            try
            {
                await _unitOfWork.Complete();
                return response;
            }
            catch (DbUpdateConcurrencyException)
            {
                return new ApiResponse<string>("تغيّرت حالة الطلب أو حركة مالية أثناء الحفظ. حدّث البيانات وحاول مرة أخرى.", false, 409);
            }
        }
    }
}
