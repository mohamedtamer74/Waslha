namespace Template.Application.Dtos
{
    public class BaseUserDto : IEntityDto
    {
        public int? Id { get; set; }
        public string? Name { get; set; }
        public string? Username { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public virtual string? DeviceToken { get; set; }
    }
}
