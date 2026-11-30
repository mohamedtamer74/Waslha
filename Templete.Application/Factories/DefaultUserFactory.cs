using Templete.Application.Services.Factories;

namespace Templete.Application.Factories
{
    public class DefaultUserFactory(UserRequest model, IStringLocalizer localizer) : UserFactory(model, localizer)
    {
        public override User CreateUser(UserRequest model, IStringLocalizer localizer)
        {
            var userRequest = model as UserRequest;
            return new User
            {
                UserName = userRequest.Username,
                Email = userRequest.Email,
                Name = userRequest.Name,
                PhoneNumber = userRequest.PhoneNumber,
                LastAction = LastAction.Insert,
                CreateDate = DateTime.Now
            };
        }
    }
}
