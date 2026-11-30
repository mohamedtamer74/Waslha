

using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;
using Templete.Domain.Consts;

namespace Templete.Domain.Interfaces
{
    public interface IBaseRepository<T> where T : class
    {
        IEnumerable<T> GetAllAsync(Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
                   Expression<Func<T, object>>? orderBy = null, string? orderByDirection = OrderBy.Descending);

        Task<T?> GetAsync(Expression<Func<T, bool>> predicate,
              Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null);

        Task AddAsync(T entity);
        IQueryable<T> AsQueryable(Expression<Func<T, bool>>? predicate = null);
        Task AddAsync(List<T> entity);

        void Update(T entity);

        void UpdateRange(List<T> entity);

        void Delete(T entity);
        Task<bool> IsExists(Expression<Func<T, bool>> predicate);

    }
}
