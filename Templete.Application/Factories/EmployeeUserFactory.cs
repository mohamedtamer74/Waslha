using Templete.Application.Services.Factories;

namespace Templete.Application.Factories
{
    public class EmployeeUserFactory(UserRequest model, IStringLocalizer localizer) : UserFactory(model, localizer)
    {
        public override User CreateUser(UserRequest model, IStringLocalizer localizer)
        {
            var employeeRequest = model as UserEmployeeRequest;
            return new User
            {
                UserName = model.Username,
                Email = model.Email,
                Name = model.Name,
                PhoneNumber = model.PhoneNumber,
                MerchantId = employeeRequest?.MerchantId,
                LastAction = LastAction.Insert,
                CreateDate = DateTime.Now
            };
        }
    }
}
