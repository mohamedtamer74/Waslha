namespace Templete.Application.Dtos
{
    public class OrderItemDto : IEntityDto
    {
        public int? Id { get; set; }
        public int OrderId { get; set; }
        public string ItemType { get; set; } = null!;
        public int Quantity { get; set; }
        public ItemSensitivity Sensitivity { get; set; }
    }
}
