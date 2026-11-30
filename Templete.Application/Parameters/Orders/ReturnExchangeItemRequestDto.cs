namespace Templete.Application.Parameters;

public class ReturnExchangeItemRequestDto
{
    public string ItemType { get; set; } = null!;
    public int Quantity { get; set; }

    public ItemSensitivity Sensitivity { get; set; } // حساسية العنصر (مثلا: طعام، مشروبات، إلخ)
}
