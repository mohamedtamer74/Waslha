namespace Templete.Domain.Entities;

public class Area : EntityBase, IUniqueChecker<Area>
{
    public string Name { get; set; } = null!;
    public int CityId { get; set; }
    public City City { get; set; } = null!;

    public decimal DeliveryPrice { get; set; } // السعر الثابت للتوصيل في هذه المنطقة

    public ICollection<DeliveryAreaAssignment> DeliveryAreaAssignments { get; set; } = [];

    public async Task<string?> CheckForDuplicates(IBaseRepository<Area> repository, IStringLocalizer localizer)
    {
        if (await repository.IsExists(u => u.Name.Trim().ToLower() == Name.Trim().ToLower() && u.CityId == CityId && u.Id != Id))
            return string.Format(localizer[JsonKey.AlreadyExist], Name);

        return null;
    }
}
