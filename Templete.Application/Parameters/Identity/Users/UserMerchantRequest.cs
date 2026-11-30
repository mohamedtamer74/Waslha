namespace Template.Application.Dtos
{
    public class UserMerchantRequest : UserRequest
    {
        public int FreeDeliveryRetries { get; set; }
        public int FreeReturnRetries { get; set; }
        public List<int> BusinessFieldIds { get; set; } = [];
    }
}
