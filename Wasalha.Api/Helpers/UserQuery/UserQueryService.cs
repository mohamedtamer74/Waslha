using System.Linq.Expressions;

namespace Wasalha.Api.Helpers
{
    public class UserQueryService : IUserQueryService
    {
        private readonly IBaseRepository<User> _userRepository;

        public UserQueryService(IBaseRepository<User> userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<Pagination<TDto>> GetUsersByRoleAsync<TDto>(
            BaseSpecPrams<TDto> specParams,
            string? roleName = null,
            Expression<Func<User, bool>>? extraFilter = null) where TDto : class, IEntityDto
        {
            var query = _userRepository.AsQueryable().AsNoTracking();

            if (!string.IsNullOrWhiteSpace(roleName))
            {
                query = query.Where(u => u.UserRoles.Any(ur => ur.Role.Name == roleName));
            }

            if (extraFilter is not null)
            {
                query = query.Where(extraFilter);
            }

            var projectedQuery = query.ProjectToType<TDto>()
                                      .DynamicSearch(specParams)
                                      .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await projectedQuery.CountAsync();
            var data = !specParams.isPagingEnabled
                ? await projectedQuery.ToListAsync()
                : await projectedQuery.Skip((specParams.pageIndex - 1) * specParams.pageSize)
                                      .Take(specParams.pageSize)
                                      .ToListAsync();

            return new Pagination<TDto>(
                specParams.pageIndex,
                specParams.pageSize,
                data.Count,
                data,
                totalItems
            );
        }
    }
}
