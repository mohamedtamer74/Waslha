namespace Templete.Application.Dtos;

public class DeliveryAttemptDto : IEntityDto
{
    public int? Id { get; set; }
    public int OrderId { get; set; }

    public int CreatedById { get; set; }
    public string CreatedByName { get; set; } = string.Empty;


    public int DeliveryId { get; set; } // الموصل اللي كان مسؤول عن الأوردر في الحالة دي
    public string? DeliveryName { get; set; } // اسم الموصل اللي كان مسؤول عن الأوردر في الحالة دي

    public int AttemptNumber { get; set; }
    public DateTime AttemptDate { get; set; }
    public bool IsFree { get; set; } // this.order.bussins.marchent.FreeDeliveryRetries > AttemptNumber
    public decimal DeliveryPrice { get; set; } // this.order.Area.DeliveryPrice
    public bool IsPaid { get; set; } = false; // هل تم دفع مصاريف التوصيل لهذه المحاولة
    public Payer Payer { get; set; }
    public string? PayerName { get; set; } // اسم الشخص اللي دفع مصاريف التوصيل 
    public string? FailureReason { get; set; }
}
