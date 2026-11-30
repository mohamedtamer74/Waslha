namespace Templete.Application.Parameters;

public class ReturnOrderAttemptRequestDto
{
    public int ReturnOrderId { get; set; }
    public Payer Payer { get; set; }
    public string? FailureReason { get; set; } // السبب في فشل المحاولة (مثلاً: العميل غير موجود)
}
