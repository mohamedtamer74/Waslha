using Templete.Application.Services.Factories;

namespace Templete.Application.Factories
{
    public static class UserCreateFactory
    {
        public static User CreateUser(UserRequest model, IStringLocalizer localizer)
        {
            UserFactory factory;

            if (model is UserMerchantRequest)
                factory = new MerchantUserFactory(model, localizer);
            else if (model is UserDeliveryRequest)
                factory = new DeliveryUserFactory(model, localizer);
            else if (model is UserEmployeeRequest)
                factory = new EmployeeUserFactory(model, localizer);
            else
                factory = new DefaultUserFactory(model, localizer);

            return factory.CreateUser(model, localizer);
        }
    }

}
