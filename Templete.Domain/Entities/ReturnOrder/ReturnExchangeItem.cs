
namespace Templete.Domain.Entities;

public class ReturnExchangeItem : EntityBase
{
    public int ReturnOrderId { get; set; }
    public ReturnOrder ReturnOrder { get; set; } = null!;

    public string ItemType { get; set; } = null!;
    public int Quantity { get; set; }

    public ItemSensitivity Sensitivity { get; set; } // حساسية العنصر (مثلا: طعام، مشروبات، إلخ)
}
