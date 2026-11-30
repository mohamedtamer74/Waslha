using System.Security.Claims;

namespace Wasalha.Api.Controllers.Orders;

internal static class OrderBusinessAccess
{
    internal const string Readers = AppRoles.Admin + "," + AppRoles.Merchant + "," + AppRoles.Employee;
    internal const string Creators = AppRoles.Merchant + "," + AppRoles.Employee;
    internal const string Managers = AppRoles.Admin + "," + AppRoles.Merchant;

    internal static IQueryable<Business> ForAccount(this IQueryable<Business> businesses, ClaimsPrincipal account,
        bool includeAdmin = false)
    {
        if (includeAdmin && account.IsInRole(AppRoles.Admin))
            return businesses;

        if (account.GetUserId() is int userId)
        {
            if (account.IsInRole(AppRoles.Merchant))
                return businesses.Where(business => business.MerchantId == userId);
            if (account.IsInRole(AppRoles.Employee))
                return businesses.Where(business => business.BusinessAssignments.Any(link =>
                    link.UserId == userId && link.User.MerchantId == business.MerchantId));
        }

        return businesses.Where(_ => false);
    }
}
