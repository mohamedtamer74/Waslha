using Templete.Application.Services.Factories;

namespace Templete.Application.Factories
{
    public class DeliveryUserFactory(UserRequest model, IStringLocalizer localizer) : UserFactory(model, localizer)
    {
        public override User CreateUser(UserRequest model, IStringLocalizer localizer)
        {
            var deliveryRequest = model as UserDeliveryRequest;
            //if (deliveryRequest?.DeliveryEarningMethod == DeliveryEarningMethod.PerOrder &&
            //    deliveryRequest.DeliveryEarningPerOrder == null)
            //{
            //    throw new ArgumentException(Localizer[JsonKey.DeliveryEarningPerOrderRequired]);
            //}

            return new User
            {
                UserName = model.Username,
                Email = model.Email,
                Name = model.Name,
                PhoneNumber = model.PhoneNumber,
                Phone2 = deliveryRequest?.Phone2,
                DeliveryEarningMethod = deliveryRequest?.DeliveryEarningMethod,
                DeliveryEarningPerOrder = deliveryRequest?.DeliveryEarningPerOrder,
                Vehicle = deliveryRequest != null ? new Vehicle
                {
                    Brand = deliveryRequest.VehicleBrand,
                    Model = deliveryRequest.VehicleModel,
                    PlateNumber = deliveryRequest.VehiclePlateNumber
                } : null,
                LastAction = LastAction.Insert,
                CreateDate = DateTime.Now
            };
        }
    }
}
