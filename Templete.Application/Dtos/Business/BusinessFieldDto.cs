namespace Templete.Application.Dtos;

public class BusinessFieldDto : IEntityDto
{
    public int? Id { get; set; }
    public string Name { get; set; } = null!;
}
