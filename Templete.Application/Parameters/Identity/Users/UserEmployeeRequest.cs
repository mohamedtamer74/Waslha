namespace Template.Application.Dtos
{
    public class UserEmployeeRequest : UserRequest
    {
        public int MerchantId { get; set; }
        public List<int>? BusinessIds { get; set; }
    }
}
