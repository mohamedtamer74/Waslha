using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Address;

public abstract class AddressAdministrationController<T, TDto, TInput> : BaseApiController<T, TDto, TInput>
    where T : EntityBase, IEntity
    where TDto : class, IEntityDto
    where TInput : class
{
    protected AddressAdministrationController(IServiceProvider services, IStringLocalizer<T> localization)
        : base(services, localization)
    {
    }

    [Authorize(Roles = AppRoles.Admin)]
    public override Task<IActionResult> Add(TInput addDto) => base.Add(addDto);

    [Authorize(Roles = AppRoles.Admin)]
    public override Task<IActionResult> Update(int id, TInput updateDto) => base.Update(id, updateDto);

    [Authorize(Roles = AppRoles.Admin)]
    public override async Task<IActionResult> Delete(int id)
    {
        if (await HasChildLocations(id))
            return Conflict(new ApiResponse<string>("الموقع مرتبط بأماكن تابعة له. احذف الأماكن التابعة أولًا.", false));

        return await base.Delete(id);
    }

    protected virtual Task<bool> HasChildLocations(int id) => Task.FromResult(false);
}
