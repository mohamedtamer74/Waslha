using Microsoft.AspNetCore.Authorization;
using Templete.Core.Consts;

namespace Wasalha.Api.Controllers.Address;

[ApiController]
[AllowAnonymous]
[Route("api/public/orders")]
public sealed class PublicDeliveryLocationsController(
    IBaseRepository<Governorate> governorates,
    IBaseRepository<City> cities,
    IBaseRepository<Area> areas) : ControllerBase
{
    [HttpGet("governorates")]
    public Task<List<PublicDeliveryLocationOption>> GetGovernorates(CancellationToken cancellationToken) =>
        governorates.AsQueryable()
            .AsNoTracking()
            .OrderBy(governorate => governorate.Name)
            .ThenBy(governorate => governorate.Id)
            .Select(governorate => new PublicDeliveryLocationOption(governorate.Id, governorate.Name))
            .ToListAsync(cancellationToken);

    [HttpGet("cities/{governorateId:int}")]
    public Task<List<PublicDeliveryLocationOption>> GetCities(int governorateId, CancellationToken cancellationToken) =>
        cities.AsQueryable(city => city.GovernorateId == governorateId &&
                                   city.Governorate.LastAction != LastActionName.Delete)
            .AsNoTracking()
            .OrderBy(city => city.Name)
            .ThenBy(city => city.Id)
            .Select(city => new PublicDeliveryLocationOption(city.Id, city.Name))
            .ToListAsync(cancellationToken);

    [HttpGet("areas/{cityId:int}")]
    public Task<List<PublicDeliveryAreaOption>> GetAreas(int cityId, CancellationToken cancellationToken) =>
        areas.AsQueryable(area => area.CityId == cityId &&
                                   area.City.LastAction != LastActionName.Delete &&
                                   area.City.Governorate.LastAction != LastActionName.Delete)
            .AsNoTracking()
            .OrderBy(area => area.Name)
            .ThenBy(area => area.Id)
            .Select(area => new PublicDeliveryAreaOption(area.Id, area.Name, area.DeliveryPrice))
            .ToListAsync(cancellationToken);
}

public sealed record PublicDeliveryLocationOption(int Id, string Name);

public sealed record PublicDeliveryAreaOption(int Id, string Name, decimal DeliveryPrice);
