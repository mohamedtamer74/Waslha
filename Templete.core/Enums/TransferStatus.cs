namespace Templete.Core.Enums;

public enum TransferStatus
{
    [DisplayName("Pending", "قيد الانتظار")]
    Pending = 0,

    [DisplayName("Approved", "مقبول")]
    Approved = 1,

    [DisplayName("Rejected", "مرفوض")]
    Rejected = 2
}