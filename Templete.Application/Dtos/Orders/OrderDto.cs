namespace Templete.Application.Dtos;

public class OrderDto : IEntityDto
{
    public int? Id { get; set; }

    public int CreatedById { get; set; } // ID of the user who created the order
    public string CreatedByName { get; set; } = string.Empty; // Name of the user who created the order

    public int BusinessId { get; set; }
    public string BusinessName { get; set; } = string.Empty;

    public int? DeliveryId { get; set; }
    public string? DeliveryName { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    public int AreaId { get; set; }
    public string AreaName { get; set; } = string.Empty;
    public decimal AreaPrice { get; set; } // من Area تلقائيًا

    public decimal DeliveryPrice { get; set; }
    public decimal OrderPrice { get; set; }

    public PaymentMethod PaymentMethod { get; set; }
    public DeliveryStatus DeliveryStatus { get; set; }

    public DateTime ScheduledDeliveryDate { get; set; }

    public DateTime CreateDate { get; set; }

    public List<OrderItemDto> Items { get; set; } = [];
    public OrderFinancialDto OrderFinancial { get; set; } = new OrderFinancialDto();
}

public class OrderFinancialDto
{
    public decimal TotalAmount { get; set; } // إجمالي قيمة الأوردر
    public decimal MerchantShare { get; set; } // اللي المفروض يوصله من التاجر
    public decimal CompanyShare { get; set; } // اللي المفروض توصله الشركة

    public bool IsCompanyPaid { get; set; } = false; // هل الشركة استلمت الفلوس؟
    public DateTime? CompanyPaymentDate { get; set; } // تاريخ استلام الشركة للفلوس

    public bool IsDriverCashDelivered { get; set; } = false; // هل السائق سلم الفلوس؟
    public DateTime? DriverCashDeliveryDate { get; set; } // تاريخ تسليم السائق للفلوس

    public List<DeliveryShareDto> DeliveryShares { get; set; } = []; // تفاصيل حصص التوصيل
}

public class DeliveryShareDto
{
    public int DeliveryId { get; set; } // ID of the delivery person
    public string DeliveryName { get; set; } = string.Empty; // Name of the delivery person
    public decimal Amount { get; set; } // Amount to be paid to the delivery person
}