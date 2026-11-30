
namespace Wasalha.Api.Controllers.Address
{
    public class AreasController : AddressAdministrationController<Area, AreaDto, AreaRequestDto>
    {
        private readonly IBaseRepository<DeliveryAreaAssignment> _deliveryAreaAssignmentRepository;
        public AreasController(IServiceProvider _serviceProvider, IStringLocalizer<Area> localization, IBaseRepository<DeliveryAreaAssignment> deliveryAreaAssignmentRepository) : base(_serviceProvider, localization)
        {
            _deliveryAreaAssignmentRepository = deliveryAreaAssignmentRepository;
        }

        [HttpPost("[action]/{cityId}")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllAreasByCityId([FromBody] BaseSpecPrams<AreaDto> specParams, int cityId)
        {
            var query = _baseRepository.AsQueryable(x => x.CityId == cityId)
                                        .AsNoTracking()
                                        .ProjectToType<AreaDto>()
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);
            int totalItems = await query.CountAsync();
            var data = new List<AreaDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<AreaDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllDeliveriesByAreaId([FromBody] BaseSpecPrams<DeliveryDto> specParams, int areaId)
        {
            var query = _deliveryAreaAssignmentRepository.AsQueryable(d => d.AreaId == areaId)
                                        .AsNoTracking()
                                        .Select(d => new DeliveryDto
                                        {
                                            Id = d.Delivery.Id,
                                            Name = d.Delivery.Name,
                                            PhoneNumber = d.Delivery.PhoneNumber,
                                            Phone2 = d.Delivery.Phone2,
                                            Username = d.Delivery.UserName,
                                            DeliveryEarningMethod = d.Delivery.DeliveryEarningMethod,
                                            DeliveryEarningPerOrder = d.Delivery.DeliveryEarningPerOrder,
                                            Latitude = d.Delivery.Latitude,
                                            Longitude = d.Delivery.Longitude,
                                            Email = d.Delivery.Email,
                                            DeviceToken = d.Delivery.DeviceToken,
                                        })
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<DeliveryDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<DeliveryDto>(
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
