namespace Templete.Application.Parameters;

public class BusinessRequestDto
{
    public string Name { get; set; } = null!;

    public int BusinessFieldId { get; set; }
    public List<string> MediaLinks { get; set; } = [];

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public int MerchantId { get; set; }
    public int GovernorateId { get; set; }
    public int? CityId { get; set; }
    public int? AreaId { get; set; }
}
