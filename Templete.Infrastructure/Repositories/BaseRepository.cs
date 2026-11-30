using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;
using Templete.Domain.Consts;
using Templete.Domain.Interfaces;
using Templete.Infrastructure.DataConfig;

namespace Templete.Infrastructure.Repositories
{
    public class BaseRepository<T> : IBaseRepository<T> where T : class
    {
        private readonly TempleteContext _context;

        public BaseRepository(TempleteContext templeteContext)
        {
            _context = templeteContext;
        }
        public IQueryable<T> AsQueryable(Expression<Func<T, bool>>? predicate = null)
            => predicate is null
                ? _context.Set<T>().AsQueryable()
                : _context.Set<T>().AsQueryable().Where(predicate);

        public IEnumerable<T> GetAllAsync(Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
                  Expression<Func<T, object>>? orderBy = null, string? orderByDirection = OrderBy.Descending)
        {
            IQueryable<T> query = _context.Set<T>().AsQueryable();

            if (include is not null)
                query = include(query);

            query = query.Where(predicate);

            if (orderBy is not null)
            {
                if (orderByDirection == OrderBy.Ascending)
                    query = query.OrderBy(orderBy);
                else
                    query = query.OrderByDescending(orderBy);
            }

            return query.ToList();
        }

        public async Task<T?> GetAsync(Expression<Func<T, bool>> predicate,
              Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null)
        {
            IQueryable<T> query = _context.Set<T>().Where(predicate);

            if (include is not null)
                query = include(query);

            return await query.FirstOrDefaultAsync();
        }

        public async Task AddAsync(T entity)
        => await _context.Set<T>().AddAsync(entity);

        public async Task AddAsync(List<T> entity)
        => await _context.Set<T>().AddRangeAsync(entity);

        public void Update(T entity)
            => _context.Set<T>().Update(entity);

        public void UpdateRange(List<T> entity)
              => _context.Set<T>().UpdateRange(entity);


        public void Delete(T entity) => _context.Remove(entity);


        public async Task<bool> IsExists(Expression<Func<T, bool>> predicate) =>
             await _context.Set<T>().AnyAsync(predicate);


    }
}
