using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Template.Application.Helpers;
using Template.Domain.Entities;
using Template.Domain.Models;
using Templete.Application.Factories;

namespace Template.Application.AuthService
{
    public class AuthService : IAuthService
    {
        #region Private Property
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<Role> _roleManager;
        private readonly JwtConfig _jwt;
        public readonly IStringLocalizer _localization;
        private readonly IImageServices _imageServices;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuthService(UserManager<User> userManager,
            RoleManager<Role> roleManager,
            IOptions<JwtConfig> jwt,
            IStringLocalizer<AuthService> localization,
            IImageServices imageServices,
            IHttpContextAccessor httpContextAccessor)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _jwt = jwt.Value;
            _localization = localization;
            _imageServices = imageServices;
            _httpContextAccessor = httpContextAccessor;
        }
        #endregion 
        public async Task<AuthResponse> RegisterAsync(UserRequest model)
        {
            if (await _userManager.FindByNameAsync(model.Username) is not null)
                return new AuthResponse { Message = string.Format(_localization[JsonKey.AlreadyExist], model.Username) };

            var user = UserCreateFactory.CreateUser(model, _localization);

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                var errors = string.Empty;

                foreach (var error in result.Errors)
                    errors += $"{error.Description},";

                return new AuthResponse { Message = errors };
            }
            var jwtSecurityToken = await CreateJwtToken(user);

            var refreshToken = GenerateRefreshToken();
            user.RefreshTokens?.Add(refreshToken);
            await _userManager.UpdateAsync(user);
            var roles = await _userManager.GetRolesAsync(user);
            return new AuthResponse
            {
                Id = user.Id,
                Email = user.Email,
                ExpiresOn = jwtSecurityToken.ValidTo,
                IsAuthenticated = true,
                Roles = roles.ToList(),
                Token = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken),
                Username = user.UserName,
                RefreshToken = refreshToken.Token,
                RefreshTokenExpiration = refreshToken.ExpiresOn,
                Message = string.Format(_localization[JsonKey.AddSucess], model.Username)
            };
        }

        public async Task<AuthResponse> EditUser(EditUserRequest model)
        {
            var delivery = model as EditDeliveryRequest;
            var user = delivery is null
                ? await _userManager.FindByNameAsync(model.Username)
                : await _userManager.Users.Include(u => u.Vehicle)
                    .SingleOrDefaultAsync(u => u.NormalizedUserName == _userManager.NormalizeName(model.Username));

            if (user is null)
                return new AuthResponse { Message = string.Format(_localization[JsonKey.InvalidUsername], model.Username) };

            if (delivery?.DeliveryEarningMethod == DeliveryEarningMethod.PerOrder && delivery.DeliveryEarningPerOrder is null)
                return new AuthResponse { Message = _localization[JsonKey.DeliveryEarningPerOrderRequired] };

            var merchant = model as EditMerchantRequest;
            var employee = model as EditEmployeeRequest;
            user.Name = model.Name ?? user.Name;
            user.PhoneNumber = model.PhoneNumber ?? user.PhoneNumber;
            user.Email = model.Email ?? user.Email;
            user.ModifiedDate = DateTime.Now;
            user.LastAction = LastAction.Update;
            user.FreeDeliveryRetries = merchant?.FreeDeliveryRetries ?? user.FreeDeliveryRetries;
            user.FreeReturnRetries = merchant?.FreeReturnRetries ?? user.FreeReturnRetries;
            user.MerchantId = employee?.MerchantId ?? user.MerchantId;

            if (delivery is not null)
            {
                user.Phone2 = delivery.Phone2 ?? user.Phone2;
                if (delivery.ClearCoordinates || (delivery.Latitude.HasValue && delivery.Longitude.HasValue))
                {
                    user.Latitude = delivery.ClearCoordinates ? null : delivery.Latitude;
                    user.Longitude = delivery.ClearCoordinates ? null : delivery.Longitude;
                }
                user.DeliveryEarningMethod = delivery.DeliveryEarningMethod;
                user.DeliveryEarningPerOrder = delivery.DeliveryEarningPerOrder ?? user.DeliveryEarningPerOrder;
                user.Vehicle ??= new Vehicle();
                user.Vehicle.Brand = delivery.VehicleBrand;
                user.Vehicle.Model = delivery.VehicleModel;
                user.Vehicle.PlateNumber = delivery.VehiclePlateNumber;
            }

            var result = model.Password is null
                ? await _userManager.UpdateAsync(user)
                : await _userManager.ResetPasswordAsync(user,
                    await _userManager.GeneratePasswordResetTokenAsync(user), model.Password);

            if (!result.Succeeded)
                return new AuthResponse { Message = string.Join(", ", result.Errors.Select(error => error.Description)) };

            return new AuthResponse { Id = user.Id, Username = user.UserName, IsAuthenticated = true };
        }

        public async Task<AuthResponse> GetTokenForUserAsync(string username)
        {
            var authModel = new AuthResponse();

            var user = await _userManager.FindByNameAsync(username);

            var jwtSecurityToken = await CreateJwtToken(user);
            var rolesList = await _userManager.GetRolesAsync(user);

            authModel.IsAuthenticated = true;
            authModel.Token = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);
            authModel.Email = user.Email;
            authModel.Username = user.UserName;
            authModel.ExpiresOn = jwtSecurityToken.ValidTo;
            authModel.Roles = rolesList.ToList();

            if (user.RefreshTokens.Any(t => t.IsActive))
            {
                var activeRefreshToken = user.RefreshTokens.FirstOrDefault(t => t.IsActive);
                authModel.RefreshToken = activeRefreshToken.Token;
                authModel.RefreshTokenExpiration = activeRefreshToken.ExpiresOn;
            }
            else
            {
                var refreshToken = GenerateRefreshToken();
                authModel.RefreshToken = refreshToken.Token;
                authModel.RefreshTokenExpiration = refreshToken.ExpiresOn;
                user.RefreshTokens.Add(refreshToken);
                await _userManager.UpdateAsync(user);
            }

            return authModel;
        }
        public async Task<AuthResponse> GetTokenAsync(TokenRequest model)
        {
            var authModel = new AuthResponse();

            var user = await _userManager.FindByNameAsync(model.Username);

            if (user is null || !await _userManager.CheckPasswordAsync(user, model.Password))
            {
                authModel.Message = string.Format(_localization[JsonKey.InvalidUsernameOrPassword], model.Username);
                return authModel;
            }

            _httpContextAccessor.HttpContext!.Items["CurrentUserId"] = user.Id;

            var jwtSecurityToken = await CreateJwtToken(user);
            var rolesList = await _userManager.GetRolesAsync(user);

            user.DeviceToken = model.DeviceToken;
            await _userManager.UpdateAsync(user);

            authModel.Message = _localization[JsonKey.Login];
            authModel.IsAuthenticated = true;
            authModel.Token = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);
            authModel.Email = user.Email;
            authModel.Username = user.UserName;
            authModel.PhoneNumber = user.PhoneNumber!;
            authModel.ExpiresOn = jwtSecurityToken.ValidTo;
            authModel.Roles = rolesList.ToList();
            authModel.Id = user.Id;
            authModel.DeviceToken = user.DeviceToken;

            if (user.RefreshTokens.Any(t => t.IsActive))
            {
                var activeRefreshToken = user.RefreshTokens.FirstOrDefault(t => t.IsActive);
                authModel.RefreshToken = activeRefreshToken.Token;
                authModel.RefreshTokenExpiration = activeRefreshToken.ExpiresOn;
            }
            else
            {
                var refreshToken = GenerateRefreshToken();
                authModel.RefreshToken = refreshToken.Token;
                authModel.RefreshTokenExpiration = refreshToken.ExpiresOn;
                user.RefreshTokens.Add(refreshToken);
                await _userManager.UpdateAsync(user);
            }

            return authModel;
        }

        public async Task<string> AddRoleAsync(AddRoleRequest model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);

            if (user is null || !await _roleManager.RoleExistsAsync(model.Role))
                return string.Format(_localization[JsonKey.InvalidUserIdOrRole]);

            if (await _userManager.IsInRoleAsync(user, model.Role))
                return string.Format(_localization[JsonKey.AlreadyExist]);

            var result = await _userManager.AddToRoleAsync(user, model.Role);

            return result.Succeeded ? string.Empty : string.Format(_localization[JsonKey.SomeError]);
        }

        private async Task<JwtSecurityToken> CreateJwtToken(User user)
        {
            var userClaims = await _userManager.GetClaimsAsync(user);

            var roleNames = await _userManager.GetRolesAsync(user);

            var roles = await _roleManager.Roles
                   .Where(r => roleNames.Contains(r.Name))
                   .ToListAsync();
            var roleClaims = new List<Claim>();
            foreach (var role in roleNames)
                roleClaims.Add(new Claim(LocalClaimType.Roles, role));


            //var permissionClaims = new List<Claim>();
            //foreach (var role in roles)
            //{
            //    var permissions = await _roleManager.GetClaimsAsync(role);
            //    foreach (var permission in permissions)
            //        roleClaims.Add(new Claim(LocalClaimType.Permissions, permission.Value, permission.ValueType));
            //}


            var claims = new[]
            {
                new Claim(LocalClaimType.UserName, user.UserName??""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            }
            .Union(userClaims)
            // .Union(permissionClaims)
            .Union(roleClaims);

            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
            var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);

            var jwtSecurityToken = new JwtSecurityToken(
                issuer: _jwt.Issuer,
                audience: _jwt.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwt.DurationInMinutes),
                signingCredentials: signingCredentials);

            return jwtSecurityToken;
        }

        public async Task<AuthResponse> RefreshTokenAsync(string token)
        {
            var authModel = new AuthResponse();

            var user = await _userManager.Users.SingleOrDefaultAsync(u => u.RefreshTokens.Any(t => t.Token == token));

            if (user == null)
            {
                authModel.Message = "Invalid token";
                return authModel;
            }

            var refreshToken = user.RefreshTokens.Single(t => t.Token == token);

            if (!refreshToken.IsActive)
            {
                authModel.Message = "Inactive token";
                return authModel;
            }

            refreshToken.RevokedOn = DateTime.UtcNow;

            var newRefreshToken = GenerateRefreshToken();
            user.RefreshTokens.Add(newRefreshToken);
            var update = await _userManager.UpdateAsync(user);
            if (!update.Succeeded)
                return new AuthResponse { Message = "Invalid token" };

            var jwtToken = await CreateJwtToken(user);
            authModel.IsAuthenticated = true;
            authModel.Id = user.Id;
            authModel.Token = new JwtSecurityTokenHandler().WriteToken(jwtToken);
            authModel.ExpiresOn = jwtToken.ValidTo;
            authModel.Email = user.Email;
            authModel.Username = user.UserName;
            var roles = await _userManager.GetRolesAsync(user);
            authModel.Roles = roles.ToList();
            authModel.RefreshToken = newRefreshToken.Token;
            authModel.RefreshTokenExpiration = newRefreshToken.ExpiresOn;

            return authModel;
        }

        public async Task<bool> RevokeTokenAsync(string token)
        {
            var user = await _userManager.Users.SingleOrDefaultAsync(u => u.RefreshTokens.Any(t => t.Token == token));

            if (user == null)
                return false;

            var refreshToken = user.RefreshTokens.Single(t => t.Token == token);

            if (!refreshToken.IsActive)
                return false;

            refreshToken.RevokedOn = DateTime.UtcNow;
            return (await _userManager.UpdateAsync(user)).Succeeded;
        }

        private RefreshToken GenerateRefreshToken()
        {
            var randomNumber = new byte[32];

            using var generator = new RNGCryptoServiceProvider();

            generator.GetBytes(randomNumber);

            return new RefreshToken
            {
                Token = Convert.ToBase64String(randomNumber),
                ExpiresOn = DateTime.UtcNow.AddDays(1),
                CreatedOn = DateTime.UtcNow
            };
        }
        //public async Task<DisplayRolePermissions> GetRolePermissionsAsync(int RoleId)
        //{
        //    var Role = await _roleManager.FindByIdAsync(RoleId.ToString());
        //    if (Role == null)
        //        return new DisplayRolePermissions { Message = string.Format(_localization[JsonKey.NotFound], RoleId) };

        //    var RoleClaims = _roleManager.GetClaimsAsync(Role).Result.Select(c => c.Value).ToList();
        //    var allClaims = Permissions.GenerateAllPermissions();
        //    var allPermissions = allClaims.Select(p => new CheckBoxPermissions { DisplayValue = p }).ToList();
        //    foreach (var permission in allPermissions)
        //    {
        //        if (RoleClaims.Any(c => c == permission.DisplayValue))
        //            permission.IsSelected = true;
        //    }

        //    var result = new DisplayRolePermissions
        //    {
        //        RoleId = Role.Id,
        //        RoleCalims = allPermissions
        //    };

        //    return result;
        //}

        //public async Task<DisplayRolePermissions> AddPermissionsToRole(DisplayRolePermissions rolePermissions)
        //{
        //    var Role = await _roleManager.FindByIdAsync(rolePermissions.RoleId.ToString());
        //    if (Role == null)
        //        return new DisplayRolePermissions { Message = string.Format(_localization[JsonKey.NotFound], rolePermissions.RoleId) };

        //    var RoleClaims = await _roleManager.GetClaimsAsync(Role);

        //    // Remove existing claims that are no longer selected
        //    foreach (var claim in RoleClaims.Where(c => c.Type == "Permission"))
        //    {
        //        if (rolePermissions.RoleCalims.Any(c => c.DisplayValue == claim.Value && !c.IsSelected))
        //        {
        //            await _roleManager.RemoveClaimAsync(Role, claim);
        //        }
        //    }


        //    // Add selected claims that the Role doesn't already have
        //    var selectedClaims = rolePermissions.RoleCalims.Where(c => c.IsSelected).ToList();
        //    foreach (var item in selectedClaims)
        //    {
        //        if (!RoleClaims.Any(c => c.Type == "Permission" && c.Value == item.DisplayValue))
        //        {
        //            await _roleManager.AddClaimAsync(Role, new Claim("Permission", item.DisplayValue));
        //        }
        //    }


        //    return new DisplayRolePermissions { Message = string.Format(_localization[JsonKey.AddSucess], rolePermissions.RoleId) };
        //}

        public async Task<AuthResponse> AuthenticateExternalUserAsync(ExternalLoginRequest request)
        {
            var authModel = new AuthResponse();
            var user = await _userManager.FindByEmailAsync(request.Email);
            var hasLogin = await _userManager.FindByLoginAsync(request.LoginProvider, request.LoginProviderKey);
            //if (hasLogin == null)
            //{
            //    authModel.Message = string.Format(_localization[JsonKey.InvalidUsernameOrPassword], request.Email);
            //    return authModel;
            //}
            if (user == null && hasLogin == null)
            {
                user = new User
                {
                    UserName = request.Email,
                    Email = request.Email,
                    Name = request.Name,
                    CreateDate = DateTime.Now,
                    LastAction = LastAction.Insert,
                    //ImageUrl = request.ImageUrl
                };
                var result = await _userManager.CreateAsync(user);
                if (!result.Succeeded)
                {
                    return new AuthResponse
                    {
                        IsAuthenticated = false,
                        Message = "Failed to create a new user with Google credentials."
                    };
                }
                // Add the external login if it doesn't exist
                var loginInfo = new UserLoginInfo(request.LoginProvider, request.LoginProviderKey, request.LoginProvider);
                await _userManager.AddLoginAsync(user, loginInfo);
            }


            //if (user.ImageUrl is null)
            //{
            //    user.ImageUrl = request.ImageUrl;
            //}
            user.DeviceToken = request.DeviceToken;
            await _userManager.UpdateAsync(user);

            var jwtSecurityToken = await CreateJwtToken(user);
            var rolesList = await _userManager.GetRolesAsync(user);

            user.DeviceToken = request.DeviceToken;
            await _userManager.UpdateAsync(user);

            authModel.IsAuthenticated = true;
            authModel.Token = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);
            authModel.Email = user.Email;
            authModel.Username = user.UserName;
            authModel.ExpiresOn = jwtSecurityToken.ValidTo;
            authModel.Roles = rolesList.ToList();
            authModel.Id = user.Id;
            authModel.DeviceToken = user.DeviceToken;

            if (user.RefreshTokens.Any(t => t.IsActive))
            {
                var activeRefreshToken = user.RefreshTokens.FirstOrDefault(t => t.IsActive);
                authModel.RefreshToken = activeRefreshToken.Token;
                authModel.RefreshTokenExpiration = activeRefreshToken.ExpiresOn;
            }
            else
            {
                var refreshToken = GenerateRefreshToken();
                authModel.RefreshToken = refreshToken.Token;
                authModel.RefreshTokenExpiration = refreshToken.ExpiresOn;
                user.RefreshTokens.Add(refreshToken);
                await _userManager.UpdateAsync(user);
            }

            return authModel;

        }
    }
}
