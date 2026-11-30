namespace Template.Application.Dtos
{
    public class EditUserRequest
    {
        [StringLength(50)]
        public string Username { get; set; }
        [StringLength(256)]
        public string? Password { get; set; }

        [StringLength(128)]
        public string? Email { get; set; }

        [StringLength(100)]
        public string? Name { get; set; }

        public string PhoneNumber { set; get; }

        //public List<string>? Roles { get; set; } 
    }
}
