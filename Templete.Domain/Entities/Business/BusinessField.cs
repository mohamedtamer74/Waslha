
namespace Templete.Domain.Entities;

public class BusinessField : EntityBase, IUniqueChecker<BusinessField>
{
    public string Name { get; set; } = null!;

    public ICollection<UserBusinessField> UserBusinessFields { get; set; } = [];

    public async Task<string?> CheckForDuplicates(IBaseRepository<BusinessField> repository, IStringLocalizer localizer)
    {
        if (await repository.IsExists(u => u.Name.Trim().ToLower() == Name.Trim().ToLower() && u.Id != Id))
            return string.Format(localizer[JsonKey.AlreadyExist], Name);
        return null;
    }
}
