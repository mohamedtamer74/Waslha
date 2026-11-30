using System.Linq.Expressions;

namespace Wasalha.Api.Helpers;

public interface IUserQueryService
{
    Task<Pagination<TDto>> GetUsersByRoleAsync<TDto>(
        BaseSpecPrams<TDto> specParams,
        string? roleName = null,
        Expression<Func<User, bool>>? extraFilter = null
    ) where TDto : class, IEntityDto;
}
