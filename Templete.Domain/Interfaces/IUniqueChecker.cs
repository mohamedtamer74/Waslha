namespace Template.Domain.Interfaces
{
    public interface IUniqueChecker<T> where T : class
    {
        Task<string?> CheckForDuplicates(IBaseRepository<T> repository, IStringLocalizer localizer);
    }
}