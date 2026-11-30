
namespace Wasalha.Api.Helpers
{
    public class MappingConfigurations : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            #region User
            config.NewConfig<User, UserResponse>()
                .Map(dest => dest.Username, src => src.UserName)
                .Map(dest => dest.Roles, src => src.UserRoles.Select(ur => new RoleResponse
                {
                    Id = ur.Role.Id,
                    Name = ur.Role.Name!
                }));

            config.NewConfig<User, MerchantDto>()
                .Map(dest => dest.Username, src => src.UserName)
                .TwoWays();

            config.NewConfig<User, MerchantDetailsDto>()
                .Inherits<User, MerchantDto>()
                .Map(dest => dest.BusinessFieldIds, src => src.UserBusinessFields.Select(field => field.BusinessFieldId));

            config.NewConfig<User, DeliveryDto>()
                .Map(dest => dest.Username, src => src.UserName)
                .Map(dest => dest.Phone2, src => src.Phone2)
                .Map(dest => dest.Latitude, src => src.Latitude)
                .Map(dest => dest.Longitude, src => src.Longitude)
                .Map(dest => dest.DeliveryEarningMethod, src => src.DeliveryEarningMethod)
                .Map(dest => dest.DeliveryEarningPerOrder, src => src.DeliveryEarningPerOrder)
                .TwoWays();

            config.NewConfig<User, DeliveryDetailsDto>()
                .Inherits<User, DeliveryDto>()
                .Map(dest => dest.VehicleBrand, src => src.Vehicle!.Brand)
                .Map(dest => dest.VehicleModel, src => src.Vehicle!.Model)
                .Map(dest => dest.VehiclePlateNumber, src => src.Vehicle!.PlateNumber)
                .Map(dest => dest.AreaIds, src => src.DeliveryAreaAssignments.Select(assignment => assignment.AreaId));

            config.NewConfig<User, EmployeeDto>()
                .Map(dest => dest.Username, src => src.UserName)
                .Map(dest => dest.MerchantId, src => src.MerchantId)
                .Map(dest => dest.MerchantName, src => src.Merchant.UserName)
                .Map(dest => dest.BusinessAssignments, src => src.BusinessAssignments)
                .TwoWays();
            #endregion

            #region Address
            config.NewConfig<Governorate, GovernorateDto>()
                .TwoWays();
            config.NewConfig<Governorate, GovernorateRequestDto>()
                .TwoWays();
            #endregion

            #region Business
            config.NewConfig<Business, BusinessDto>()
                .Map(dest => dest.BusinessFieldName, src => src.BusinessField.Name)
                .Map(dest => dest.MerchantName, src => src.Merchant.UserName)
                .Map(dest => dest.GovernorateName, src => src.Governorate.Name)
                .Map(dest => dest.CityName, src => src.City.Name)
                .Map(dest => dest.AreaName, src => src.Area.Name)
                .Map(dest => dest.EmployeeBusinesses, src => src.BusinessAssignments)
                .TwoWays();

            config.NewConfig<BusinessAssignment, EmployeeBusinessDto>()
                .Map(dest => dest.UserId, src => src.UserId)
                .Map(dest => dest.Name, src => src.User.Name)
                .TwoWays();
            #endregion

            #region BusinessAssignment
            config.NewConfig<BusinessAssignment, UserResponse>()
                .Map(dest => dest.Id, src => src.UserId)
                .Map(dest => dest.Username, src => src.User.UserName)
                .Map(dest => dest.Name, src => src.User.Name)
                .Map(dest => dest.Email, src => src.User.Email)
                .Map(dest => dest.PhoneNumber, src => src.User.PhoneNumber)
                .Map(dest => dest.DeviceToken, src => src.User.DeviceToken)
                .TwoWays();
            #endregion

            #region Order
            config.NewConfig<Order, OrderDto>()
                .Map(dest => dest.CreatedById, src => src.CreatedUserId)
                .Map(dest => dest.CreatedByName, src => src.CreatedBy.Name)
                .Map(dest => dest.CreateDate, src => src.CreateDate)
                .Map(dest => dest.BusinessName, src => src.Business.Name)
                .Map(dest => dest.DeliveryName, src => src.Delivery.Name)
                .Map(dest => dest.AreaName, src => src.Area.Name)
                .Map(dest => dest.AreaPrice, src => src.Area.DeliveryPrice)
                .Map(dest => dest.CustomerName, src => src.CustomerName)
                .Map(dest => dest.CustomerPhone, src => src.CustomerPhone)
                .TwoWays();

            TypeAdapterConfig<OrderRequestDto, Order>
                .NewConfig()
                .Ignore(dest => dest.Area);

            config.NewConfig<OrderItem, OrderItemDto>()
                .TwoWays();

            config.NewConfig<OrderStatusHistory, OrderStatusHistoryDto>()
                .Map(dest => dest.StatusDate, src => src.CreateDate)
                .Map(dest => dest.Status, src => src.Status)
                .Map(dest => dest.StatusName, src => src.Status.GetDisplayName())
                .Map(dest => dest.DeliveryName, src => src.Delivery.Name)
                .TwoWays();

            config.NewConfig<OrderFinancial, OrderFinancialDto>()
                .TwoWays();

            config.NewConfig<DeliveryShare, DeliveryShareDto>()
                .Map(dest => dest.DeliveryName, src => src.Delivery.Name)
                .TwoWays();

            config.NewConfig<OrderItemRequestDto, OrderItem>()
                    .TwoWays();

            config.NewConfig<ReturnExchangeItem, ReturnExchangeItemRequestDto>()
                .TwoWays();


            #endregion

            #region DeliveryAttempt
            config.NewConfig<DeliveryAttempt, DeliveryAttemptDto>()
                .Map(dest => dest.CreatedById, src => src.CreatedUserId)
                .Map(dest => dest.CreatedByName, src => src.CreatedBy.Name)
                .Map(dest => dest.DeliveryName, src => src.Delivery.Name)
                .Map(dest => dest.Payer, src => src.Payer)
                .Map(dest => dest.PayerName, src => src.Payer.GetDisplayName())
                .TwoWays();
            config.NewConfig<DeliveryAttemptRequestDto, DeliveryAttempt>()
                .Map(dest => dest.Payer, src => src.Payer)
                .TwoWays();
            #endregion

            #region DeliveryCashCollection
            config.NewConfig<DeliveryCashCollection, DeliveryCashCollectionDto>()
                .Map(dest => dest.DeliveryName, src => src.Delivery.Name)
                .TwoWays();
            #endregion

            #region Transaction
            config.NewConfig<Wallet, WalletDto>()
                .Map(dest => dest.UserName, src => src.User.Name);

            config.NewConfig<Transaction, TransactionDto>()
                .Map(dest => dest.UserName, src => src.Wallet.User.Name)
                .Map(dest => dest.WalletId, src => src.Wallet.Id)
                .Map(dest => dest.TransactionDate, src => src.CreateDate)
                .TwoWays();
            #endregion

            #region TransferOrder
            config.NewConfig<TransferOrder, TransferOrderDto>()
                .Map(dest => dest.FromDeliveryName, src => src.FromDelivery.Name)
                .Map(dest => dest.ToDeliveryName, src => src.ToDelivery.Name)
                .Map(dest => dest.StatusName, src => src.Status.GetDisplayName())
                .TwoWays();
            #endregion
        }
    }
}
