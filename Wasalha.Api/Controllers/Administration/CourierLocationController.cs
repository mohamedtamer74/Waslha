using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Wasalha.Api.Controllers.Administration;

[ApiController]
[Authorize(Roles = AppRoles.Delivery)]
[Route("api/courier/location")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CourierLocationController(IBaseRepository<User> users) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (!TryGetCourierId(out var id)) return Unauthorized();

        var location = await Courier(id).AsNoTracking().Select(user => new { user.Latitude, user.Longitude })
            .FirstOrDefaultAsync(cancellationToken);
        return location is null ? NotFound(new { message = "حساب المندوب غير متاح." }) : Ok(location);
    }

    [HttpPut]
    public async Task<IActionResult> Update(UpdateCourierLocationRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCourierId(out var id)) return Unauthorized();

        if (request.Latitude is not (>= -90 and <= 90) || request.Longitude is not (>= -180 and <= 180))
            return BadRequest(new { message = "أرسل خط عرض وخط طول صالحين." });

        // تغيير رمز التزامن يمنع تعديلاً قديماً للحساب من استبدال الموقع الجديد.
        var stamp = Guid.NewGuid().ToString();
        var updated = await Courier(id).ExecuteUpdateAsync(update => update
            .SetProperty(user => user.Latitude, request.Latitude)
            .SetProperty(user => user.Longitude, request.Longitude)
            .SetProperty(user => user.ConcurrencyStamp, stamp), cancellationToken);

        return updated == 1 ? NoContent() : NotFound(new { message = "حساب المندوب غير متاح." });
    }

    private bool TryGetCourierId(out int id) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id) && id > 0;

    private IQueryable<User> Courier(int id) =>
        users.AsQueryable(user => user.Id == id && user.UserRoles.Any(role => role.Role.Name == AppRoles.Delivery));
}

public sealed record UpdateCourierLocationRequest(double? Latitude, double? Longitude);
