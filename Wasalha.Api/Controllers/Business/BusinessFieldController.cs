using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers;

[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Merchant)]
public class BusinessFieldController(IServiceProvider services, IStringLocalizer<BusinessField> localization)
    : BaseApiController<BusinessField, BusinessFieldDto, BusinessFieldRequestDto>(services, localization)
{
    protected override IQueryable<BusinessField> ReadQuery()
    {
        var query = base.ReadQuery();
        if (User.IsInRole(AppRoles.Admin)) return query;

        var userId = User.GetUserId();
        return query.Where(field => field.UserBusinessFields.Any(link => link.UserId == userId));
    }

    [Authorize(Roles = AppRoles.Admin)]
    public override Task<IActionResult> Add([FromBody] BusinessFieldRequestDto addDto)
    {
        if (string.IsNullOrWhiteSpace(addDto.Name)) return InvalidName();
        addDto.Name = addDto.Name.Trim();
        return base.Add(addDto);
    }

    [Authorize(Roles = AppRoles.Admin)]
    public override Task<IActionResult> Update(int id, [FromBody] BusinessFieldRequestDto updateDto)
    {
        if (string.IsNullOrWhiteSpace(updateDto.Name)) return InvalidName();
        updateDto.Name = updateDto.Name.Trim();
        return base.Update(id, updateDto);
    }

    [Authorize(Roles = AppRoles.Admin)]
    public override async Task<IActionResult> Delete(int id)
    {
        if (await WriteQuery().AnyAsync(field => field.Id == id && field.UserBusinessFields.Any())
            || await _unitOfWork.repository<Business>().AsQueryable(business => business.BusinessFieldId == id).AnyAsync())
            return Conflict(new ApiResponse<string>("مجال النشاط مرتبط بتاجر أو بنشاط مسجّل.", false));

        return await base.Delete(id);
    }

    private Task<IActionResult> InvalidName() =>
        Task.FromResult<IActionResult>(BadRequest(new ApiResponse<string>("اكتب اسم مجال النشاط.", false)));
}
