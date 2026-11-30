using Microsoft.AspNetCore.Authorization;
using Templete.Infrastructure.DataConfig;

namespace Wasalha.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class UsersController(
        TempleteContext context,
        IBaseRepository<User> userRepository,
        IAuthService authService,
        UserManager<User> userManager,
        RoleManager<Role> roleManager,
        IUserQueryService userQueryService,
        IStringLocalizer<UsersController> localization) : ControllerBase
    {
        [HttpPost("[action]", Name = "CreateAdminOrAccountant")]
        [Authorize(Roles = AppRoles.Admin)]
        public Task<IActionResult> CreateAdminOrAccountant([FromQuery] string roleName, [FromForm] UserRequest model)
        {
            var role = new[] { AppRoles.Admin, AppRoles.Accountant }
                .FirstOrDefault(allowed => allowed.Equals(roleName, StringComparison.OrdinalIgnoreCase));
            return role is null
                ? Task.FromResult<IActionResult>(BadRequest(new ApiResponse<string>("نوع الحساب غير متاح.", false)))
                : CreateAccountAsync(model, role);
        }

        [HttpPost("[action]", Name = "CreateMerchant")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> CreateMerchant([FromForm] UserMerchantRequest model)
        {
            if (model.FreeDeliveryRetries < 0 || model.FreeReturnRetries < 0)
                return BadRequest(new ApiResponse<string>("عدد المحاولات المجانية لا يمكن أن يكون سالبًا.", false));

            var ids = model.BusinessFieldIds.Distinct().ToArray();
            var fields = await context.Set<BusinessField>().Where(field => ids.Contains(field.Id)).Select(field => field.Id).ToListAsync();
            if (fields.Count != ids.Length) return InvalidAssignments();

            return await CreateAccountAsync(model, AppRoles.Merchant, user =>
            {
                context.Set<Wallet>().Add(new Wallet { UserId = user.Id, Balance = 0 });
                foreach (var id in fields)
                    user.UserBusinessFields.Add(new UserBusinessField { UserId = user.Id, BusinessFieldId = id });
            });
        }

        [HttpPost("[action]", Name = "CreateEmployee")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Merchant)]
        public async Task<IActionResult> CreateEmployee([FromForm] UserEmployeeRequest model)
        {
            model.MerchantId = EmployeeMerchant(model.MerchantId);
            if (!await IsMerchantAsync(model.MerchantId))
                return BadRequest(new ApiResponse<string>("اختر تاجرًا مسجّلًا.", false));

            var ids = (model.BusinessIds ?? []).Distinct().ToArray();
            var businesses = await EmployeeBusinessesAsync(model.MerchantId, ids);
            if (businesses.Count != ids.Length) return InvalidAssignments();

            return await CreateAccountAsync(model, AppRoles.Employee, user =>
            {
                foreach (var id in businesses)
                    user.BusinessAssignments.Add(new BusinessAssignment { UserId = user.Id, BusinessId = id });
            });
        }

        [HttpPost("[action]", Name = "CreateDelivery")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> CreateDelivery([FromForm] UserDeliveryRequest model)
        {
            if (ValidateDelivery(model.DeliveryEarningMethod, model.DeliveryEarningPerOrder) is { } invalid)
                return invalid;

            var ids = model.AreaIds.Distinct().ToArray();
            var areas = await context.Set<Area>().Where(area => ids.Contains(area.Id)).Select(area => area.Id).ToListAsync();
            if (areas.Count != ids.Length) return InvalidAssignments();

            return await CreateAccountAsync(model, AppRoles.Delivery, user =>
            {
                if (model.DeliveryEarningMethod == DeliveryEarningMethod.Wallet)
                    context.Set<Wallet>().Add(new Wallet { UserId = user.Id, Balance = 0 });
                foreach (var id in areas)
                    user.DeliveryAreaAssignments.Add(new DeliveryAreaAssignment { DeliveryId = user.Id, AreaId = id });
            });
        }

        [HttpPut("EditUser", Name = "EditUser")]
        public async Task<IActionResult> EditUserAsync([FromForm] EditUserRequest model)
        {
            if (!User.IsInRole(AppRoles.Admin))
            {
                var account = await userManager.FindByNameAsync(model.Username);
                if (account is null || account.Id != User.GetUserId()) return Forbid();
            }

            var result = await authService.EditUser(model);
            return EditResult(model, result.IsAuthenticated, result.Message);
        }

        [HttpPut("[action]", Name = "EditMerchant")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> EditMerchant([FromForm] EditMerchantRequest model)
        {
            if (model.FreeDeliveryRetries < 0 || model.FreeReturnRetries is < 0)
                return BadRequest(new ApiResponse<string>("عدد المحاولات المجانية لا يمكن أن يكون سالبًا.", false));

            var ids = model.BusinessFieldIds.Distinct().ToArray();
            var fields = await context.Set<BusinessField>().Where(field => ids.Contains(field.Id)).Select(field => field.Id).ToListAsync();
            if (fields.Count != ids.Length) return InvalidAssignments();

            return await EditProfileAsync(model, AppRoles.Merchant, async user =>
            {
                await context.Entry(user).Collection(account => account.UserBusinessFields).LoadAsync();
                context.RemoveRange(user.UserBusinessFields.Where(field => !fields.Contains(field.BusinessFieldId)).ToList());
                foreach (var id in fields.Except(user.UserBusinessFields.Select(field => field.BusinessFieldId)))
                    user.UserBusinessFields.Add(new UserBusinessField { UserId = user.Id, BusinessFieldId = id });
            });
        }

        [HttpPut("[action]", Name = "EditDelivery")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> EditDelivery([FromForm] EditDeliveryRequest model)
        {
            if (model.ClearCoordinates && (model.Latitude.HasValue || model.Longitude.HasValue))
                return BadRequest(new ApiResponse<string>("اختر تحديث إحداثيات الموقع أو حذفها.", false));

            if (ValidateDelivery(model.DeliveryEarningMethod, model.DeliveryEarningPerOrder, model.Latitude, model.Longitude) is { } invalid)
                return invalid;

            var ids = model.AreaIds.Distinct().ToArray();
            var areas = await context.Set<Area>().Where(area => ids.Contains(area.Id)).Select(area => area.Id).ToListAsync();
            if (areas.Count != ids.Length) return InvalidAssignments();

            return await EditProfileAsync(model, AppRoles.Delivery, async user =>
            {
                if (model.DeliveryEarningMethod == DeliveryEarningMethod.Wallet &&
                    !await context.Set<Wallet>().AnyAsync(wallet => wallet.UserId == user.Id))
                    context.Set<Wallet>().Add(new Wallet { UserId = user.Id, Balance = 0 });

                await context.Entry(user).Collection(account => account.DeliveryAreaAssignments).LoadAsync();
                context.RemoveRange(user.DeliveryAreaAssignments.Where(area => !areas.Contains(area.AreaId)).ToList());
                foreach (var id in areas.Except(user.DeliveryAreaAssignments.Select(area => area.AreaId)))
                    user.DeliveryAreaAssignments.Add(new DeliveryAreaAssignment { DeliveryId = user.Id, AreaId = id });
            });
        }

        [HttpPut("[action]", Name = "EditEmployee")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Merchant)]
        public async Task<IActionResult> EditEmployee([FromForm] EditEmployeeRequest model)
        {
            model.MerchantId = EmployeeMerchant(model.MerchantId);
            if (!await IsMerchantAsync(model.MerchantId))
                return BadRequest(new ApiResponse<string>("اختر تاجرًا مسجّلًا.", false));

            var ids = (model.BusinessIds ?? []).Distinct().ToArray();
            var businesses = await EmployeeBusinessesAsync(model.MerchantId, ids);
            if (businesses.Count != ids.Length) return InvalidAssignments();

            return await EditProfileAsync(model, AppRoles.Employee, async user =>
            {
                await context.Entry(user).Collection(account => account.BusinessAssignments).LoadAsync();
                context.RemoveRange(user.BusinessAssignments.Where(business => !businesses.Contains(business.BusinessId)).ToList());
                foreach (var id in businesses.Except(user.BusinessAssignments.Select(business => business.BusinessId)))
                    user.BusinessAssignments.Add(new BusinessAssignment { UserId = user.Id, BusinessId = id });
            }, employeeMerchantId: model.MerchantId);
        }

        [HttpPost("[action]")]
        [HttpPost("/[action]")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> GetAllUsers([FromBody] UserSpecParams specParams)
        {
            var query = userRepository.AsQueryable().AsNoTracking();
            if (!string.IsNullOrWhiteSpace(specParams.RoleName))
            {
                var normalizedRole = roleManager.NormalizeKey(specParams.RoleName);
                query = query.Where(user => user.UserRoles.Any(role => role.Role.NormalizedName == normalizedRole));
            }

            var projected = query.ProjectToType<UserResponse>()
                .DynamicSearch(specParams)
                .DynamicSort(specParams.SortColumn, specParams.SortDirection);
            var count = await projected.CountAsync();
            var data = specParams.isPagingEnabled
                ? await projected.Skip((specParams.pageIndex - 1) * specParams.pageSize).Take(specParams.pageSize).ToListAsync()
                : await projected.ToListAsync();
            return Ok(new Pagination<UserResponse>(specParams.pageIndex, specParams.pageSize, data.Count, data, count));
        }

        [HttpPost("[action]")]
        [HttpPost("/[action]")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> GetAllMerchants([FromBody] BaseSpecPrams<MerchantDto> specParams) =>
            Ok(await userQueryService.GetUsersByRoleAsync<MerchantDto>(specParams, AppRoles.Merchant));

        [HttpPost("[action]")]
        [HttpPost("/[action]")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> GetAllDeliveries([FromBody] BaseSpecPrams<DeliveryDto> specParams) =>
            Ok(await userQueryService.GetUsersByRoleAsync<DeliveryDto>(specParams, AppRoles.Delivery));

        [HttpPost("[action]")]
        [HttpPost("/[action]")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Merchant)]
        public async Task<IActionResult> GetAllEmployees([FromBody] BaseSpecPrams<EmployeeDto> specParams)
        {
            var merchantId = User.IsInRole(AppRoles.Admin) ? null : User.GetUserId();
            return Ok(await userQueryService.GetUsersByRoleAsync<EmployeeDto>(
                specParams, AppRoles.Employee, merchantId.HasValue ? user => user.MerchantId == merchantId : null));
        }

        [HttpGet("[action]", Name = "GetUserInfo")]
        public async Task<IActionResult> GetUserInfo()
        {
            var userId = User.GetUserId();
            return Ok(await userRepository.AsQueryable(user => user.Id == userId)
                .AsNoTracking().ProjectToType<UserResponse>().FirstOrDefaultAsync());
        }

        [HttpGet("[action]", Name = "GetUserById")]
        [Authorize(Roles = AppRoles.Admin)]
        public Task<IActionResult> GetUserById([FromQuery] int id) =>
            GetProfileAsync<UserResponse>(userRepository.AsQueryable(user => user.Id == id), id);

        [HttpGet("[action]", Name = "GetMerchantById")]
        [Authorize(Roles = AppRoles.Admin)]
        public Task<IActionResult> GetMerchantById([FromQuery] int id) =>
            GetProfileAsync<MerchantDetailsDto>(FindProfile(id, AppRoles.Merchant), id);

        [HttpGet("[action]", Name = "GetDeliveryById")]
        [Authorize(Roles = AppRoles.Admin)]
        public Task<IActionResult> GetDeliveryById([FromQuery] int id) =>
            GetProfileAsync<DeliveryDetailsDto>(FindProfile(id, AppRoles.Delivery), id);

        [HttpGet("[action]", Name = "GetEmployeeById")]
        [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Merchant)]
        public Task<IActionResult> GetEmployeeById([FromQuery] int id)
        {
            var query = FindProfile(id, AppRoles.Employee);
            var merchantId = User.GetUserId();
            if (!User.IsInRole(AppRoles.Admin)) query = query.Where(user => user.MerchantId == merchantId);
            return GetProfileAsync<EmployeeDto>(query, id);
        }

        [HttpDelete("[action]", Name = "DeleteUser")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> DeleteUser([FromQuery] int id)
        {
            if (id == User.GetUserId()) return BadRequest(new ApiResponse<string>("لا يمكنك حذف حسابك الحالي.", false));
            var user = await userManager.FindByIdAsync(id.ToString());
            if (user is null) return AccountNotFound(id);
            try
            {
                var result = await userManager.DeleteAsync(user);
                return result.Succeeded
                    ? Ok(new ApiResponse<string>(string.Format(localization[JsonKey.deleteSucess], user.UserName), true))
                    : BadRequest(new ApiResponse<string>(IdentityErrors(result), false));
            }
            catch (DbUpdateException)
            {
                return Conflict(new ApiResponse<string>("الحساب مرتبط ببيانات تشغيلية ولا يمكن حذفه.", false));
            }
        }

        [HttpPost("[action]", Name = "AddUserToRole")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> AddUserToRole([FromBody] UserRoleRequest model)
        {
            var ids = model.RoleIds.Distinct().ToArray();
            var requested = await roleManager.Roles.Where(role => ids.Contains(role.Id)).Select(role => role.Name!).ToListAsync();
            if (requested.Count != ids.Length)
                return BadRequest(new ApiResponse<string>("أحد الأدوار المحددة غير موجود.", false));
            if (model.UserId == User.GetUserId() && !requested.Contains(AppRoles.Admin, StringComparer.OrdinalIgnoreCase))
                return BadRequest(new ApiResponse<string>("لا يمكنك إزالة دور الإدارة من حسابك الحالي.", false));

            await using var transaction = await context.Database.BeginTransactionAsync();
            var user = await userManager.FindByIdAsync(model.UserId.ToString());
            if (user is null) return AccountNotFound(model.UserId);
            var existing = await userManager.GetRolesAsync(user);
            var remove = existing.Except(requested, StringComparer.OrdinalIgnoreCase).ToArray();
            var add = requested.Except(existing, StringComparer.OrdinalIgnoreCase).ToArray();
            if (remove.Length > 0)
            {
                var result = await userManager.RemoveFromRolesAsync(user, remove);
                if (!result.Succeeded) return BadRequest(new ApiResponse<string>(IdentityErrors(result), false));
            }
            if (add.Length > 0)
            {
                var result = await userManager.AddToRolesAsync(user, add);
                if (!result.Succeeded) return BadRequest(new ApiResponse<string>(IdentityErrors(result), false));
            }
            await transaction.CommitAsync();
            return Ok(new ApiResponse<string>(string.Format(localization[JsonKey.AddSucess], model.UserId), true));
        }

        private async Task<IActionResult> CreateAccountAsync(UserRequest model, string role, Action<User>? configure = null)
        {
            if (!await roleManager.RoleExistsAsync(role))
                return Conflict(new ApiResponse<string>("الدور المطلوب غير متاح.", false));

            await using var transaction = await context.Database.BeginTransactionAsync();
            var result = await authService.RegisterAsync(model);
            if (!result.IsAuthenticated) return BadRequest(new ApiResponse<string>(result.Message!, false));

            var user = await userManager.FindByIdAsync(result.Id.ToString());
            if (user is null) return AccountNotFound(result.Id);
            var assigned = await userManager.AddToRoleAsync(user, role);
            if (!assigned.Succeeded) return BadRequest(new ApiResponse<string>(IdentityErrors(assigned), false));

            configure?.Invoke(user);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            return Ok(new ApiResponse<string>(string.Format(localization[JsonKey.AddSucess], model.Username), true));
        }

        private async Task<IActionResult> EditProfileAsync(EditUserRequest model, string role, Func<User, Task> configure,
            int? employeeMerchantId = null)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            var user = await userManager.FindByNameAsync(model.Username);
            if (user is null || !await userManager.IsInRoleAsync(user, role))
                return AccountNotFound(model.Username);
            if (employeeMerchantId.HasValue && !User.IsInRole(AppRoles.Admin))
            {
                var roles = await userManager.GetRolesAsync(user);
                if (user.MerchantId != employeeMerchantId || roles.Any(name => name != AppRoles.Employee)) return Forbid();
            }

            var result = await authService.EditUser(model);
            if (!result.IsAuthenticated) return EditResult(model, false, result.Message);
            await configure(user);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            return EditResult(model, true, null);
        }

        private IActionResult EditResult(EditUserRequest model, bool success, string? message) =>
            success
                ? Ok(new ApiResponse<string>(string.Format(localization[JsonKey.UpdateSucess], model.Username), true))
                : BadRequest(new ApiResponse<string>(message ?? "تعذّر تعديل الحساب.", false));

        private int EmployeeMerchant(int merchantId) =>
            User.IsInRole(AppRoles.Admin) ? merchantId : User.GetUserId().GetValueOrDefault();

        private Task<bool> IsMerchantAsync(int id) => FindProfile(id, AppRoles.Merchant).AnyAsync();

        private Task<List<int>> EmployeeBusinessesAsync(int merchantId, int[] ids) =>
            context.Set<Business>().Where(business => business.MerchantId == merchantId && ids.Contains(business.Id))
                .Select(business => business.Id).ToListAsync();

        private IQueryable<User> FindProfile(int id, string role) =>
            userRepository.AsQueryable(user => user.Id == id && user.UserRoles.Any(link => link.Role.Name == role));

        private async Task<IActionResult> GetProfileAsync<T>(IQueryable<User> query, int id) where T : class
        {
            var result = await query.AsNoTracking().ProjectToType<T>().FirstOrDefaultAsync();
            return result is null ? AccountNotFound(id) : Ok(new ApiResponse<T>(result));
        }

        private IActionResult AccountNotFound(object id) =>
            NotFound(new ApiResponse<string>(string.Format(localization[JsonKey.NotFound], id), false));

        private IActionResult InvalidAssignments() =>
            BadRequest(new ApiResponse<string>("بعض العناصر المحددة غير موجودة أو لا تتبع الحساب المطلوب.", false));

        private IActionResult? ValidateDelivery(DeliveryEarningMethod method, decimal? rate, double? latitude = null, double? longitude = null)
        {
            if (!Enum.IsDefined(method))
                return BadRequest(new ApiResponse<string>("اختر طريقة صرف عمولة مسجّلة.", false));

            if (latitude.HasValue != longitude.HasValue)
                return BadRequest(new ApiResponse<string>("أدخل خط العرض والطول معًا أو اتركهما فارغين.", false));

            if ((latitude is { } lat && lat is not (>= -90 and <= 90)) ||
                (longitude is { } lng && lng is not (>= -180 and <= 180)))
                return BadRequest(new ApiResponse<string>("خط العرض أو خط الطول خارج النطاق المسموح.", false));

            if (method == DeliveryEarningMethod.PerOrder && rate is null)
                return BadRequest(new ApiResponse<string>("أدخل نسبة العمولة عند اختيار التسوية حسب الطلب.", false));

            if (rate is { } value && (value < 0 || value > 9999999999999999.99m || decimal.Round(value, 2) != value))
                return BadRequest(new ApiResponse<string>("أدخل نسبة عمولة غير سالبة، مع رقمين عشريين بحد أقصى.", false));

            return null;
        }

        private static string IdentityErrors(IdentityResult result) =>
            string.Join(", ", result.Errors.Select(error => error.Description));
    }
}
