using System.Collections;
using Templete.Domain.Interfaces;
using Templete.Infrastructure.Repositories;

namespace Templete.Infrastructure.DataConfig;

public class UnitOfWork : IUnitOfWork
{
    private readonly TempleteContext _TempleteContext;
    private Hashtable _repositories;

    public UnitOfWork(TempleteContext TempleteContext)
    {
        _TempleteContext = TempleteContext;
    }

    public async Task<int> Complete()
    {
        return await _TempleteContext.SaveChangesAsync();
    }
    public IBaseRepository<TEntity> repository<TEntity>() where TEntity : EntityBase
    {
        if (_repositories == null) _repositories = new Hashtable();
        var Type = typeof(TEntity).Name;
        if (!_repositories.ContainsKey(Type))
        {
            var repositiryType = typeof(BaseRepository<>);
            var repositoryInstance = Activator.CreateInstance(
                repositiryType.MakeGenericType(typeof(TEntity)), _TempleteContext);
            _repositories.Add(Type, repositoryInstance);
        }
        return (IBaseRepository<TEntity>)_repositories[Type];
    }
    public void Dispose()
    {
        _TempleteContext.Dispose();
    }
}
