namespace Templete.Application.Dtos;

public class BusinessAssignmentDto : IEntityDto
{
    public int? Id { get; set; }
    public int? BusinessId { get; set; }
    public string? BusinessName { get; set; }
}
