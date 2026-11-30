namespace Templete.Application.Parameters;

public class SettlementRequestDto
{
    public int UserId { get; set; }

    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }

    public string? Notes { get; set; }
    public int? ExpectedCount { get; set; }
    public decimal? ExpectedTotal { get; set; }
    public BalanceDirection? ExpectedDirection { get; set; }
}
