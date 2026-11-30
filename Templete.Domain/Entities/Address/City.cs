namespace Templete.Domain.Entities;

public class City : EntityBase, IUniqueChecker<City>
{
    public string Name { get; set; } = null!;
    public int GovernorateId { get; set; }
    public Governorate Governorate { get; set; } = null!;
    public ICollection<Area> Areas { get; set; } = [];

    public async Task<string?> CheckForDuplicates(IBaseRepository<City> repository, IStringLocalizer localizer)
    {
        if (await repository.IsExists(u => u.Name.Trim().ToLower() == Name.Trim().ToLower() && u.GovernorateId == GovernorateId && u.Id != Id))
            return string.Format(localizer[JsonKey.AlreadyExist], Name);

        return null;
    }
}
