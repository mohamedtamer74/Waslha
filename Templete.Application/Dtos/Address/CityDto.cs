namespace Templete.Application.Dtos
{
    public class CityDto : IEntityDto
    {
        public int? Id { get; set; }
        public string? Name { get; set; } = null!;
        // public GovernorateDto? Governorate { get; set; }
    }
}
