namespace Template.Application.Dtos
{
    public class UserRequest
    {

        [StringLength(100)]
        public string Name { get; set; }

        [StringLength(50)]
        public string Username { get; set; }

        [StringLength(128)]
        public string? Email { get; set; }
        public string PhoneNumber { set; get; }

        [StringLength(256)]
        public string Password { get; set; }
        //public IFormFile? Image { get; set; }

        //public List<string> Roles { get; set; } = [];

    }

    public class ExternalLoginRequest
    {
        public string LoginProviderKey { get; set; }
        public string LoginProvider { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string? ImageUrl { get; set; }
        public string? DeviceToken { get; set; }
    }
}
