namespace Templete.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IBaseRepository<TEntity> repository<TEntity>() where TEntity : EntityBase;

        Task<int> Complete();
    }
}
