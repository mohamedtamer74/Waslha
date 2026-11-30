

namespace Templete.Domain.Entities;

public class Governorate : EntityBase, IUniqueChecker<Governorate>
{
    public string Name { get; set; } = null!;
    public ICollection<City> Cities { get; set; } = [];

    public async Task<string?> CheckForDuplicates(IBaseRepository<Governorate> repository, IStringLocalizer localizer)
    {
        if (await repository.IsExists(u => u.Name.Trim().ToLower() == Name.Trim().ToLower() && u.Id != Id))
            return string.Format(localizer[JsonKey.AlreadyExist], Name);
        return null;
    }
}
