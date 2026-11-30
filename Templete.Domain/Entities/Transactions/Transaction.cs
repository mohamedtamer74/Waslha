
namespace Templete.Domain.Entities;

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

/// <summary>
/// حركة في المحفظة لها مبلغ ونوع، ويمكن تتبع التسوية المرتبطة بها عند تسجيل الربط.
/// </summary>
public class Transaction : EntityBase
{
    public int WalletId { get; set; }
    public Wallet Wallet { get; set; } = null!;

    public decimal Amount { get; set; }
    public TransactionType Type { get; set; } // يحدد الإضافة إلى الرصيد أو الخصم منه.
    public string? Note { get; set; }

    // إظهار مفتاح التسوية الموجود في قاعدة البيانات كخاصية صريحة.
    public int? SettlementId { get; set; }

    [ForeignKey(nameof(SettlementId))]
    public Settlement? Settlement { get; set; }

    // يميّز القيد المقابل للتسوية عن الحركات التي دخلت فيها.
    public bool IsSettlementAdjustment { get; set; }

    // تبقى الحالة مستقلة لدعم السجلات الموجودة، وتُفحص عند الحفظ لكشف أي تغيير متزامن.
    [ConcurrencyCheck]
    public bool IsSettled { get; set; }
}
