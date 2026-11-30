namespace Template.Application.Dtos
{
    public class EditEmployeeRequest : EditUserRequest
    {
        public int MerchantId { get; set; }
        public List<int>? BusinessIds { get; set; }
    }
}
