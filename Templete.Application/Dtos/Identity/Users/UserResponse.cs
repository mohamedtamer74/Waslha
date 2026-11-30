namespace Template.Application.Dtos
{
    public class UserResponse : BaseUserDto
    {
        public List<RoleResponse> Roles { get; set; } = [];
    }
}
