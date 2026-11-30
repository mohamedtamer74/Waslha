namespace Templete.Domain.Entities;

using Microsoft.EntityFrameworkCore;

/// <summary>
/// طلب نقل التوصيل بين مندوبين، ويضم حالته الحالية وسجل تغييراتها.
/// </summary>
public class TransferOrder : EntityBase
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int FromDeliveryId { get; set; }

    // يبقى سجل التحويل مرجعاً عند محاولة حذف أحد المندوبين حذفاً فعلياً.
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public User FromDelivery { get; set; } = null!;

    public int ToDeliveryId { get; set; }

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public User ToDelivery { get; set; } = null!;

    public ICollection<OrderTransferHistory> TransferHistories { get; set; } = [];

    public TransferStatus Status { get; set; } = TransferStatus.Pending;

    public DateTime? ReceivedDate { get; set; }
    public string? Reason { get; set; }
}

