namespace Templete.Core.Enums;

public enum OrderReturnStatus
{
    [DisplayName("Exchange", "استبدال")]
    Exchange,

    [DisplayName("Partial Return", "مرتجع جزئي")]
    PartialReturn,

    [DisplayName("Full Return", "مرتجع كلي")]
    FullReturn
}
