namespace Templete.Core.Enums;

public enum ItemSensitivity
{
    [DisplayName("Normal", "عادي")]
    Normal,

    [DisplayName("Fragile", "هش")]
    Fragile,

    [DisplayName("Breakable", "قابل للكسر")]
    Breakable,

    [DisplayName("Perishable", "قابل للتلف")]
    Perishable
}
