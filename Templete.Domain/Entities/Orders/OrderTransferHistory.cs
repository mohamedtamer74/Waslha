namespace Templete.Domain.Entities;

using Microsoft.EntityFrameworkCore;

/// <summary>
/// يسجل حالة التحويل في مرحلة معينة، مع المندوبين والطلب والتحويل المرتبطين بها.
/// </summary>
public class OrderTransferHistory : EntityBase
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int TransferOrderId { get; set; }
    public TransferOrder TransferOrder { get; set; } = null!;

    public int FromDeliveryId { get; set; }

    // يطابق سلوك الحذف المقيّد في تعريف قاعدة البيانات.
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public User FromDelivery { get; set; } = null!;

    public int ToDeliveryId { get; set; }

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public User ToDelivery { get; set; } = null!;

    public TransferStatus Status { get; set; }
    public DateTime? ReceivedDate { get; set; }
    public string? Reason { get; set; }
}
