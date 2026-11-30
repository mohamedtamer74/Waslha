

namespace Wasalha.Api.Controllers.Address
{
    public class CitiesController : AddressAdministrationController<City, CityDto, CityRequestDto>
    {
        public CitiesController(IServiceProvider serviceProvider, IStringLocalizer<City> localization) : base(serviceProvider, localization)
        {
        }

        protected override Task<bool> HasChildLocations(int id) =>
            _unitOfWork.repository<Area>().AsQueryable(area => area.CityId == id).AnyAsync();

        [HttpPost("[action]/{governorateId}")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllCitiesByGovernorateId([FromBody] BaseSpecPrams<CityDto> specParams, int governorateId)
        {
            var query = _baseRepository.AsQueryable(x => x.GovernorateId == governorateId)
                                        .AsNoTracking()
                                        .ProjectToType<CityDto>()
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);


            int totalItems = await query.CountAsync();
            var data = new List<CityDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<CityDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }
    }
}
