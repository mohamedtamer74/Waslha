
namespace Wasalha.Api.Controllers.Address
{
    public class GovernoratesController : AddressAdministrationController<Governorate, GovernorateDto, GovernorateRequestDto>
    {
        public GovernoratesController(IServiceProvider serviceProvider, IStringLocalizer<Governorate> localization) : base(serviceProvider, localization)
        {
        }

        protected override Task<bool> HasChildLocations(int id) =>
            _unitOfWork.repository<City>().AsQueryable(city => city.GovernorateId == id).AnyAsync();
    }
}
