using Microsoft.AspNetCore.Authorization;

namespace Wasalha.Api.Controllers.Administration
{
    [ApiController]
    [Authorize]
    public class RoleController : ControllerBase
    {
        #region Property
        private readonly RoleManager<Role> _roleManager;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IStringLocalizer _localization;
        public RoleController(IStringLocalizer<Role> localization,
            IUnitOfWork _unitOfWork,
            RoleManager<Role> roleManager)
        {
            _roleManager = roleManager;
            this._unitOfWork = _unitOfWork;
            _localization = localization;
        }
        #endregion

        #region CRUD
        [AllowAnonymous]
        [HttpGet]
        [Route("/api/Role/GetAllRoles/", Name = "GetAllRoles")]
        [ProducesResponseType(typeof(Pagination<RoleResponse>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllRoles()
        {
            var roleResponse = await _roleManager.Roles.AsNoTracking()
                .ProjectToType<RoleResponse>()
                .ToListAsync();
            return StatusCode(200, new ApiResponse<List<RoleResponse>>(roleResponse));
        }
        //[HttpPost]
        //[Route("/api/Role/AddRole", Name = "AddRole")]
        //[ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        //[ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        //public async Task<IActionResult> AddRole([FromForm] RoleRequest RoleRequest)
        //{
        //    string message = string.Empty;
        //    var role = await _roleManager.FindByNameAsync(RoleRequest.Name);
        //    if (role != null)
        //    {
        //        message = string.Format(_localization[JsonKey.AlreadyExist], RoleRequest.Name);
        //        return StatusCode(404, new ApiResponse<string>(message, false));
        //    }

        //    #region Add Record
        //    var newRole = new Role();
        //    newRole.Name = RoleRequest.Name;
        //    newRole.LastAction = LastAction.Insert;
        //    newRole.CreatedDate = DateTime.Now;
        //    #endregion

        //    await _roleManager.CreateAsync(newRole);
        //    await _unitOfWork.Complete();

        //    message = string.Format(_localization[JsonKey.AddSucess], newRole.Name);
        //    return StatusCode(200, new ApiResponse<string>(message, true));
        //}

        //[HttpPut("UpdateRole/{id}")]
        //[ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        //[ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        //public async Task<IActionResult> UpdateRole(int id, [FromBody] RoleRequest RoleRequest)
        //{
        //    string message = string.Empty;
        //    var role = await _roleManager.FindByIdAsync(id.ToString());
        //    if (role == null)
        //    {
        //        message = string.Format(_localization[JsonKey.NotFound],$"RoleId: {id}");
        //        return StatusCode(404, new ApiResponse<string>(message, false));
        //    }

        //    #region Update Record
        //    _mapper.Map(RoleRequest, role);
        //    role.LastAction = LastAction.Update;
        //    role.ModifiedDate = DateTime.Now;
        //    #endregion

        //    await _roleManager.UpdateAsync(role);
        //    await _unitOfWork.Complete();

        //    message = string.Format(_localization[JsonKey.UpdateSucess], role.Name);
        //    return StatusCode(200, new ApiResponse<string>(message, true));
        //}

        //[HttpDelete]
        //[Route("/api/Role/DeleteRole/", Name = "DeleteRole")]
        //[ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        //[ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        //public async Task<IActionResult> DeleteRole([FromQuery] int Id)
        //{
        //    string message = string.Empty;
        //    var role = await _roleManager.FindByIdAsync(Id.ToString());
        //    if (role == null)
        //    {
        //        message = string.Format(_localization[JsonKey.NotFound], Id);
        //        return StatusCode(404, new ApiResponse<string>(message, false));
        //    }
        //    await _roleManager.DeleteAsync(role);
        //    await _unitOfWork.Complete();
        //    message = string.Format(_localization[JsonKey.deleteSucess], role.Name);
        //    return StatusCode(200, new ApiResponse<string>(message, true));
        //}
        #endregion
    }
}
