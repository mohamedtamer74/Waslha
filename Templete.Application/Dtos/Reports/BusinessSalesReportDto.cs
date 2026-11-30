namespace Templete.Application.Dtos;

public class BusinessSalesReportDto
{
    public int? BusinessId { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public decimal TotalSales { get; set; }
    public int OrdersCount { get; set; }
}

public class BusinessSalesReportRequestDto : IReportDto
{
    public int BusinessId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
}

public class CompanyProfitDto
{
    public decimal TotalCompanyProfit { get; set; }
    public BalanceDirection ProfitDirection { get; set; }
    public int TotalOrders { get; set; }
    public int PickedUpReturns { get; set; }
    public decimal CustomerRefunds { get; set; }
    public CompanyProfitBreakdown Orders { get; set; } = new(0m, 0m, 0m, BalanceDirection.Balanced);
    public CompanyProfitBreakdown Returns { get; set; } = new(0m, 0m, 0m, BalanceDirection.Balanced);
}

public sealed record CompanyProfitBreakdown(decimal Fees, decimal CourierEarnings, decimal Net, BalanceDirection Direction);

public class CompanyProfitRequestDto : IReportDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
}


public class MerchantReportRequestDto : IReportDto
{
    public int MerchantId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
}

public class MerchantReportDto
{
    public int MerchantId { get; set; }
    public string MerchantName { get; set; } = string.Empty;

    // إجمالي الأوردرات حسب الحالة
    public int TotalOrders { get; set; }
    public int TotalAttemptedOrders { get; set; } // الأوردرات اللي اتعملها محاولة توصيل
    public int DeliveredOrders { get; set; }
    public int ReturnToMerchantOrders { get; set; }
    public int CancelledOrders { get; set; }

    // الفلوس
    public decimal TotalOrderValue { get; set; }       // إجمالي قيمة كل الأوردرات

    // صافي المستحق للتاجر
    public decimal NetPayableToMerchant { get; set; }
    public BalanceDirection NetPayableDirection { get; set; }

    // تفاصيل بالـ Orders
    public List<OrderSummaryDto> Orders { get; set; } = [];
}

public class OrderSummaryDto
{
    public int OrderId { get; set; }
    public DeliveryStatus Status { get; set; }
    public decimal OrderValue { get; set; }
    public decimal PaidToMerchant { get; set; }
}


public class DriverReportRequestDto : IReportDto
{
    public int DriverId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
}

public class DriverReportDto
{
    public int DriverId { get; set; }
    public string DriverName { get; set; } = string.Empty;

    // إحصائيات عامة
    public int TotalOrders { get; set; }          // عدد الأوردرات اللي اتكلف بيها
    public int SuccessfulOrders { get; set; }     // الأوردرات اللي اتسلمت
    public int ReturnedOrders { get; set; }       // رجعت للتاجر
    public int CancelledOrders { get; set; }      // اتلغت

    // فلوس
    public decimal TotalEarnings { get; set; }   

    // تفاصيل
    public List<DriverOrderDto> Orders { get; set; } = [];
}

public class DriverOrderDto
{
    public int OrderId { get; set; }
    public DeliveryStatus Status { get; set; }

    public decimal OrderDeliveryPrice { get; set; } // السعر الأساسي للأوردر
    public bool IsOrderPaid { get; set; }

    // كل المحاولات المرتبطة بالسواق
    public List<DriverAttemptDto> Attempts { get; set; } = [];
}

public class DriverAttemptDto
{
    public int AttemptNumber { get; set; }
    public decimal DeliveryPrice { get; set; }
    public bool IsPaid { get; set; }
}
