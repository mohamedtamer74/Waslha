using System.ComponentModel.DataAnnotations.Schema;

namespace Templete.Domain.Entities;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// محفظة مرتبطة بمستخدم واحد وتضم رصيده الحالي وسجل حركاته.
/// </summary>
public class Wallet : EntityBase
{
    public int UserId { get; set; }
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    // يقارن الحفظ بالرصيد المقروء حتى يظهر التعارض عند تعديل نفس الرصيد في عمليتين.
    [ConcurrencyCheck]
    public decimal Balance { get; set; }
    [ConcurrencyCheck]
    public BalanceDirection BalanceDirection { get; set; }

    public ICollection<Transaction> Transactions { get; set; } = [];

    /// <summary>
    /// يضيف قيداً ويحدّث الرصيد بنفس المبلغ الذي سيُحفظ.
    /// </summary>
    public Transaction Post(TransactionType type, decimal amount, string? note = null)
    {
        amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        var change = type switch
        {
            TransactionType.Credit => amount,
            TransactionType.Debit => -amount,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        var transaction = new Transaction { Wallet = this, Type = type, Amount = amount, Note = note };
        var current = BalanceDirection == Templete.Core.Enums.BalanceDirection.Debit ? -Balance : Balance;
        var next = current + change;
        Balance = Math.Abs(next);
        BalanceDirection = BalanceDirections.FromSigned(next);
        Transactions.Add(transaction);
        return transaction;
    }
}
