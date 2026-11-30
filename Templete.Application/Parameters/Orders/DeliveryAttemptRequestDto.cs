namespace Templete.Application.Parameters;

public class DeliveryAttemptRequestDto
{
    public int OrderId { get; set; }
    public Payer Payer { get; set; }
    public string? FailureReason { get; set; }
}

