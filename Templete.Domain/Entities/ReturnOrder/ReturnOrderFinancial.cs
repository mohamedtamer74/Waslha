
namespace Templete.Domain.Entities;

using System.ComponentModel.DataAnnotations.Schema;

/// <summary>
/// يجمع تكاليف المرتجع والمبالغ المتبادلة مع العميل وحصص الشركة والمندوبين.
/// </summary>
public class ReturnOrderFinancial : EntityBase
{
    public int ReturnOrderId { get; set; }
    public ReturnOrder ReturnOrder { get; set; } = null!;

    public decimal TotalReturnDeliveryCost { get; set; } // كل محاولات الاستلام
    public decimal TotalRefundToCustomer { get; set; } // المبلغ الكلي اللي هيرجع للعميل
    public decimal TotalPaidByCustomer { get; set; } // استبدال (ExchangeAmount)

    public decimal CompanyShare { get; set; } // حصة الشركة من الأوردر

    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public bool IsPaidToCompany { get; set; } = false; // هل تم دفع حصة الشركة
    public DateTime? PaidToCompanyDate { get; set; } // تاريخ دفع حصة الشركة

    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public bool IsDriverCashDelivered { get; set; }
    public DateTime? DriverCashDeliveryDate { get; set; } // تاريخ تسليم السائق للفلوس

    // خاصية تنقل مرتبطة بمفتاح مالية المرتجع الموجود حتى تُحفَظ الحصص وتُحمَّل من الطرفين.
    [InverseProperty(nameof(DeliveryShare.ReturnOrderFinancial))]
    public ICollection<DeliveryShare> DeliveryShares { get; set; } = [];
}
