

namespace Template.Application.Dtos
{
    public class TokenRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public virtual string? DeviceToken { get; set; }

    }
}
