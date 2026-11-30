using System.ComponentModel.DataAnnotations.Schema;

namespace Templete.Domain.Entities;

/// <summary>
/// يجمع تسوية مستحقات مستخدم خلال فترة محددة، مع الحركات التي تم ربطها بها.
/// </summary>
public class Settlement : EntityBase
{
    [ForeignKey(nameof(User))]
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }

    // يُحفظ المبلغ بالقيمة المطلقة ويحدد الاتجاه الطرف المستحق.
    public decimal TotalAmount { get; set; }
    public BalanceDirection Direction { get; set; }

    public string? Notes { get; set; }

    [InverseProperty(nameof(Transaction.Settlement))]
    public ICollection<Transaction> Transactions { get; set; } = [];

    public ICollection<DeliveryCashCollection> DeliveryCashCollections { get; set; } = [];
}

