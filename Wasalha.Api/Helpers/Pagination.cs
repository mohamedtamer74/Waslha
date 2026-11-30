namespace Wasalha.Api.Helpers
{
    public class Pagination<TDto> where TDto : class, IEntityDto
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 6;
        public int Count { get; set; }
        public int PagesCount { get; set; }
        public int ItemsCount { get; set; }
        public bool HasPreviousPage => PageIndex > 1;

        public bool HasNextPage => PageIndex < PagesCount;

        public IReadOnlyList<TDto> Data { get; set; }
        public Pagination(int pageIndex, int pageSize, int count, IReadOnlyList<TDto> data, int total = 0)
        {
            PageIndex = pageIndex;
            PageSize = count > pageSize ? count : pageSize;
            Count = count;
            Data = data;
            PagesCount = (int)Math.Ceiling(total / (double)PageSize);
            ItemsCount = total;
        }
    }
}
