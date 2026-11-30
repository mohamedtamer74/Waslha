using Templete.Application.Services.Factories;

namespace Templete.Application.Factories
{
    public class MerchantUserFactory(UserRequest model, IStringLocalizer localizer) : UserFactory(model, localizer)
    {
        public override User CreateUser(UserRequest model, IStringLocalizer localizer)
        {
            var merchantRequest = model as UserMerchantRequest;
            return new User
            {
                UserName = model.Username,
                Email = model.Email,
                Name = model.Name,
                PhoneNumber = model.PhoneNumber,
                FreeDeliveryRetries = merchantRequest?.FreeDeliveryRetries ?? 0,
                FreeReturnRetries = merchantRequest?.FreeReturnRetries ?? 0,
                LastAction = LastAction.Insert,
                CreateDate = DateTime.Now
            };
        }
    }
}
