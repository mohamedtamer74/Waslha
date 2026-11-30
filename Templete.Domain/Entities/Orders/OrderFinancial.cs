namespace Templete.Domain.Entities;

using System.ComponentModel.DataAnnotations.Schema;

/// <summary>
/// ملخص مالي للطلب يوضح إجمالي المبلغ ونصيب التاجر والشركة والمندوبين.
/// </summary>
public class OrderFinancial : EntityBase
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public decimal TotalAmount { get; set; } // الإجمالي المالي وقد يشمل رسوم محاولات التوصيل.
    public decimal MerchantShare { get; set; } // المبلغ المستحق للتاجر.
    public decimal CompanyShare { get; set; } // اللي المفروض توصله الشركة

    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public bool IsCompanyPaid { get; set; } = false; // هل الشركة استلمت الفلوس؟
    public DateTime? CompanyPaymentDate { get; set; } // تاريخ استلام الشركة للفلوس

    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public bool IsDriverCashDelivered { get; set; }
    public DateTime? DriverCashDeliveryDate { get; set; } // تاريخ تسليم السائق للفلوس

    [InverseProperty(nameof(DeliveryShare.OrderFinancial))]
    public ICollection<DeliveryShare> DeliveryShares { get; set; } = [];
}
