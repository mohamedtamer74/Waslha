using Microsoft.AspNetCore.Authorization;
using Template.Domain.Models;


namespace Wasalha.Controllers.Administration
{

    [ApiController]
    [AllowAnonymous]

    public class AuthenticationController : ControllerBase
    {
        #region Property
        private readonly IAuthService _authService;
        private readonly IConfiguration _configuration;
        public readonly IStringLocalizer _localization;
        public readonly IMapper _mapper;
        private readonly IImageServices _imageServices;
        public readonly IUnitOfWork unitOfWork;


        public AuthenticationController(
            IAuthService authService,
            IUnitOfWork _unitOfWork,
             IStringLocalizer<AuthenticationController> localization,
             IConfiguration configuration,
             IMapper mapper,
             IImageServices imageServices)
        {
            _authService = authService;
            _configuration = configuration;
            _localization = localization;
            _mapper = mapper;
            _imageServices = imageServices;
            unitOfWork = _unitOfWork;
        }
        #endregion

        #region Login
        [HttpPost]
        [Route("/api/Authentication/token/", Name = "GetToken")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ProducesResponseType(typeof(AuthResponse), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(AuthResponse), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetTokenAsync([FromBody] TokenRequest model)
        {
            var result = await _authService.GetTokenAsync(model);

            if (!result.IsAuthenticated)
                return StatusCode(401, new ApiResponse<AuthResponse>(result.Message!, false));

            if (!string.IsNullOrEmpty(result.RefreshToken))
                SetRefreshTokenInCookie(result.RefreshToken, result.RefreshTokenExpiration);
            return StatusCode(200, new ApiResponse<AuthResponse>(result));

        }
        #endregion

        #region Refresh Token
        [HttpGet]
        [Route("/api/Authentication/RefreshToken/", Name = "GetRefreshToken")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ProducesResponseType(typeof(AuthResponse), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(AuthResponse), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetRefreshToken()
        {
            var refreshToken = Request.Cookies["refreshToken"];

            var result = await _authService.RefreshTokenAsync(refreshToken);

            if (!result.IsAuthenticated)
                return BadRequest(result);

            SetRefreshTokenInCookie(result.RefreshToken, result.RefreshTokenExpiration);

            return Ok(result);
        }
        [HttpPost]
        [Route("/api/Authentication/RevokeToken/", Name = "GetRevokeToken")]
        [ProducesResponseType(typeof(AuthResponse), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(AuthResponse), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetRevokeToken([FromBody] RevokeToken model)
        {
            var token = model.Token ?? Request.Cookies["refreshToken"];
            if (Request.Cookies["refreshToken"] == token && !string.IsNullOrEmpty(token))
                Response.Cookies.Delete("refreshToken", new CookieOptions
                {
                    HttpOnly = true, Secure = true, SameSite = SameSiteMode.None
                });

            if (string.IsNullOrEmpty(token))
                return BadRequest("Token is required!");

            var result = await _authService.RevokeTokenAsync(token);

            if (!result)
                return BadRequest("Token is invalid!");

            var message = _localization[JsonKey.SignOut].Value;
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Private Method
        [ApiExplorerSettings(IgnoreApi = true)]
        private void SetRefreshTokenInCookie(string refreshToken, DateTime expires)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Expires = expires.ToLocalTime(),
                Secure = true,
                IsEssential = true,
                SameSite = SameSiteMode.None
            };

            Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
        }
        #endregion
    }
}
