namespace Template.Application.Dtos
{
    public class EditMerchantRequest : EditUserRequest
    {
        public int FreeDeliveryRetries { get; set; }
        public int? FreeReturnRetries { get; set; }
        public List<int> BusinessFieldIds { get; set; } = [];
    }
}
