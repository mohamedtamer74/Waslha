


namespace Templete.Domain.Entities;

public class Business : EntityBase, IUniqueChecker<Business>
{
    public string Name { get; set; } = null!;

    public int BusinessFieldId { get; set; }
    public BusinessField BusinessField { get; set; } = null!;

    public List<string> MediaLinks { get; set; } = [];

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public int MerchantId { get; set; }
    public User Merchant { get; set; } = null!;

    public int GovernorateId { get; set; }
    public Governorate Governorate { get; set; } = null!;

    public int? CityId { get; set; }
    public City? City { get; set; }

    public int? AreaId { get; set; }
    public Area? Area { get; set; }

    public ICollection<BusinessAssignment> BusinessAssignments { get; set; } = [];
    public ICollection<Order> Orders { get; set; } = [];

    public async Task<string?> CheckForDuplicates(IBaseRepository<Business> repository, IStringLocalizer localizer)
    {
        if (await repository.IsExists(u => u.Name.Trim().ToLower() == Name.Trim().ToLower() && u.MerchantId == MerchantId && u.Id != Id))
            return string.Format(localizer[JsonKey.AlreadyExist], Name);
        return null;
    }
}
