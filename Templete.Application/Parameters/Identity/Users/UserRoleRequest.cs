namespace Template.Application.Parameters
{
    public class UserRoleRequest
    {
        public int UserId { get; set; }
        public List<int> RoleIds { get; set; } = [];
    }
}
