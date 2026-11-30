namespace Template.Application.Dtos
{
    public class MerchantDto : BaseUserDto
    {
        public int FreeDeliveryRetries { get; set; }
    }

    public class MerchantDetailsDto : MerchantDto
    {
        public int FreeReturnRetries { get; set; }
        public List<int> BusinessFieldIds { get; set; } = [];
    }
}
