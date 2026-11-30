namespace Templete.Application.Services.Factories
{
    public abstract class UserFactory
    {
        protected UserRequest Model { get; set; }
        protected IStringLocalizer Localizer { get; set; }

        public UserFactory(UserRequest model, IStringLocalizer localizer)
        {
            Model = model;
            Localizer = localizer;
        }
        public abstract User CreateUser(UserRequest model, IStringLocalizer localizer);
    }
}
