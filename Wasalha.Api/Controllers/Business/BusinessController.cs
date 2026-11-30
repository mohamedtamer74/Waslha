using Microsoft.AspNetCore.Authorization;
using Wasalha.Api.Controllers.Orders;

namespace Wasalha.Api.Controllers;

[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Merchant + "," + AppRoles.Employee)]
public class BusinessController(IServiceProvider services, IStringLocalizer<Business> localization,
    IBaseRepository<User> users) : BaseApiController<Business, BusinessDto, BusinessRequestDto>(services, localization)
{
    private const string Managers = AppRoles.Admin + "," + AppRoles.Merchant;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    protected override IQueryable<Business> ReadQuery() =>
        base.ReadQuery().ForAccount(User, includeAdmin: true);

    protected override IQueryable<Business> WriteQuery()
    {
        var query = base.WriteQuery();
        if (IsAdmin) return query;
        var userId = User.GetUserId();
        return query.Where(business => business.MerchantId == userId);
    }

    [HttpPost("[action]")]
    public Task<IActionResult> GetAllBusinessesByMerchantId([FromBody] BaseSpecPrams<BusinessDto> specParams, int? merchantId)
    {
        var query = ReadQuery();
        if (merchantId.HasValue && !User.IsInRole(AppRoles.Merchant))
            query = query.Where(business => business.MerchantId == merchantId);

        return GetPageAsync(query, specParams);
    }

    [Authorize(Roles = Managers)]
    public override async Task<IActionResult> Add([FromBody] BusinessRequestDto addDto)
    {
        if (!IsAdmin) addDto.MerchantId = User.GetUserId().GetValueOrDefault();
        if (await ValidateAsync(addDto) is { } invalid) return invalid;
        return await base.Add(addDto);
    }

    [Authorize(Roles = Managers)]
    public override async Task<IActionResult> Update(int id, [FromBody] BusinessRequestDto updateDto)
    {
        var existing = await WriteQuery().AsNoTracking()
            .Where(business => business.Id == id)
            .Select(business => new { business.MerchantId, business.BusinessFieldId }).FirstOrDefaultAsync();

        if (existing is null) return NotFound(new ApiResponse<string>("النشاط غير موجود.", false));
        if (!IsAdmin || updateDto.MerchantId <= 0) updateDto.MerchantId = existing.MerchantId;
        if (await ValidateAsync(updateDto, existing.BusinessFieldId) is { } invalid) return invalid;
        return await base.Update(id, updateDto);
    }

    [Authorize(Roles = Managers)]
    public override async Task<IActionResult> Delete(int id)
    {
        if (await WriteQuery().AnyAsync(business => business.Id == id && business.Orders.Any()))
            return Conflict(new ApiResponse<string>("النشاط مرتبط بطلبات مسجّلة.", false));

        return await base.Delete(id);
    }

    private async Task<IActionResult?> ValidateAsync(BusinessRequestDto request, int? previousFieldId = null)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Invalid("اكتب اسم النشاط.");
        request.Name = request.Name.Trim();

        if (!await users.AsQueryable(user => user.Id == request.MerchantId
            && user.UserRoles.Any(link => link.Role.Name == AppRoles.Merchant)).AnyAsync())
            return Invalid("اختر حساب تاجر مسجّلًا.");

        var fieldUnchanged = request.BusinessFieldId == previousFieldId;
        var mayUseAnyField = IsAdmin || fieldUnchanged;
        if (!await _unitOfWork.repository<BusinessField>().AsQueryable(field => field.Id == request.BusinessFieldId
            && (mayUseAnyField || field.UserBusinessFields.Any(link => link.UserId == request.MerchantId))).AnyAsync())
            return Invalid("اختر مجال نشاط من المجالات المسندة للتاجر.");

        if (!await _unitOfWork.repository<Governorate>().AsQueryable(governorate => governorate.Id == request.GovernorateId).AnyAsync())
            return Invalid("اختر محافظة مسجّلة.");

        if (request.CityId is int cityId && !await _unitOfWork.repository<City>()
            .AsQueryable(city => city.Id == cityId && city.GovernorateId == request.GovernorateId).AnyAsync())
            return Invalid("المدينة المختارة لا تتبع المحافظة.");

        if (request.AreaId is int areaId && !await _unitOfWork.repository<Area>()
            .AsQueryable(area => area.Id == areaId && area.CityId == request.CityId).AnyAsync())
            return Invalid("المنطقة المختارة لا تتبع المدينة.");

        return null;
    }

    private IActionResult Invalid(string message) => BadRequest(new ApiResponse<string>(message, false));
}
