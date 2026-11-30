namespace Templete.Application.Dtos;

public class SettlementDto : IEntityDto
{
    public int? Id { get; set; }
    public int UserId { get; set; }
    public string? UserName { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public decimal TotalAmount { get; set; }
    public BalanceDirection Direction { get; set; }
    public string? Notes { get; set; }
}

public sealed record SettlementPreviewDto(int Count, decimal Total, BalanceDirection Direction,
    IReadOnlyList<SettlementPreviewLine> Breakdown);

public sealed record SettlementPreviewLine(string Kind, decimal Amount);
