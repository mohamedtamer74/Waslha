namespace Templete.Application.Dtos;

public class BusinessDto : IEntityDto
{
    public int? Id { get; set; }
    public string Name { get; set; } = null!;

    public int BusinessFieldId { get; set; }
    public string BusinessFieldName { get; set; } = null!;

    public List<string> MediaLinks { get; set; } = [];

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public int MerchantId { get; set; }
    public string MerchantName { get; set; } = null!;

    public int GovernorateId { get; set; }
    public string GovernorateName { get; set; } = null!;

    public int? CityId { get; set; }
    public string? CityName { get; set; }

    public int? AreaId { get; set; }
    public string? AreaName { get; set; }

    public List<EmployeeBusinessDto> EmployeeBusinesses { get; set; } = [];
}

public class EmployeeBusinessDto
{
    public int UserId { get; set; }
    public string Name { get; set; } = null!;
}