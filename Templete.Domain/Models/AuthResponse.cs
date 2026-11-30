namespace Template.Domain.Models
{
    public class AuthResponse
    {
        public string? Message { get; set; }
        public bool IsAuthenticated { get; set; }
        public int Id { get; set; }
        public string? Username { get; set; }
        public string? Email { get; set; }
        public string PhoneNumber { get; set; }
        public virtual string? DeviceToken { get; set; }
        public virtual string? ImageUrl { get; set; }

        public List<string>? Roles { get; set; }
        public string? Token { get; set; }
        public DateTime? ExpiresOn { get; set; }

        //[JsonIgnore]
        public string? RefreshToken { get; set; }

        public DateTime RefreshTokenExpiration { get; set; }

        public int? StatusCode { get; set; }

    }
}
