namespace Templete.Domain.Entities.Bases
{
    public class BaseSpecPrams<TDto> where TDto : class, IEntityDto
    {
        public const int MaxPageSize = 50;
        private int _pageIndex { get; set; } = 1;
        public bool isPagingEnabled { get; set; } = true;
        public int pageIndex
        {
            get => _pageIndex;
            set => _pageIndex = (value > 0) ? value : 1;
        }
        public int _pageSize = 6;
        public int pageSize
        {
            get => _pageSize;
            set => _pageSize = (value > MaxPageSize) ? MaxPageSize : value <= 0 ? _pageSize : value;
        }
        public string? SortColumn { get; set; }
        public string? SortDirection { get; set; }
        public TDto? ReadDto { get; set; }
    }
}
