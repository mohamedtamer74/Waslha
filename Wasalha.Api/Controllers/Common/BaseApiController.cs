using Microsoft.AspNetCore.Authorization;
using Template.Domain.Interfaces;

namespace Wasalha.Api.Controllers.Common
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BaseApiController<T, TDto, TAdd> : ControllerBase
         where T : EntityBase, IEntity
         where TDto : class, IEntityDto
         where TAdd : class
    {
        protected IBaseRepository<T> _baseRepository;
        protected IUnitOfWork _unitOfWork;
        public readonly IStringLocalizer _localization;

        public BaseApiController(IServiceProvider _serviceProvider, IStringLocalizer<T> localization)
        {
            _unitOfWork = _serviceProvider.GetRequiredService<IUnitOfWork>();
            _baseRepository = _unitOfWork.repository<T>();
            _localization = localization;
        }

        #region Read
        protected virtual IQueryable<T> ReadQuery() => _baseRepository.AsQueryable();
        protected virtual IQueryable<T> WriteQuery() => _baseRepository.AsQueryable();
        protected virtual IQueryable<TDto> ProjectRead(IQueryable<T> records) =>
            records.AsNoTracking().ProjectToType<TDto>();

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public virtual Task<IActionResult> GetAll([FromBody] BaseSpecPrams<TDto> specParams) =>
            GetPageAsync(ReadQuery(), specParams);

        protected async Task<IActionResult> GetPageAsync(IQueryable<T> records, BaseSpecPrams<TDto> specParams)
        {
            var query = ProjectRead(records)
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<TDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();

            var pagedResult = new Pagination<TDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );

            return Ok(pagedResult);
        }
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        [HttpGet("[action]/{id}")]
        public virtual async Task<IActionResult> GetById(int id)
        {
            try
            {
                var dto = await ProjectRead(ReadQuery().Where(x => x.Id == id))
                    .FirstOrDefaultAsync();

                if (dto is null)
                {
                    var message = string.Format(_localization[JsonKey.NotFound], id);
                    return StatusCode(404, new ApiResponse<string>(message, false));
                }

                return StatusCode(200, new ApiResponse<TDto>(dto));
            }
            catch (Exception ex)
            {
                const string message = "An error occurred while processing your request";
                return StatusCode(500, new ApiResponse<TDto>(message, false, ex));
            }
        }
        #endregion

        #region Write
        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public virtual async Task<IActionResult> Add([FromBody] TAdd addDto)
        {
            string message = string.Empty;
            if (addDto is null)
            {
                message = string.Format(_localization[JsonKey.InvalidData]);
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            try
            {
                var entity = addDto.Adapt<T>();
                // Check for duplicate values
                var duplicateMessage = await CheckForDuplicateValues(entity);
                if (!string.IsNullOrEmpty(duplicateMessage))
                {
                    return StatusCode(400, new ApiResponse<string>(duplicateMessage, false));
                }
                await _baseRepository.AddAsync(entity);
                await _unitOfWork.Complete();
                return RedirectToAction(nameof(GetById), new { id = entity.Id });
            }
            catch (Exception ex)
            {
                message = "An error occurred while processing your request";
                return StatusCode(500, new ApiResponse<string>(message, false, ex));
            }

        }
        [HttpPut("[action]/{id}")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public virtual async Task<IActionResult> Update(int id, [FromBody] TAdd updateDto)
        {
            string message = string.Empty;
            if (updateDto is null)
            {
                message = string.Format(_localization[JsonKey.InvalidData]);
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            var entity = await WriteQuery().FirstOrDefaultAsync(x => x.Id == id);
            if (entity is null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"Id : {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            try
            {
                updateDto.Adapt(entity);
                // Check for duplicate values
                var duplicateMessage = await CheckForDuplicateValues(entity);
                if (!string.IsNullOrEmpty(duplicateMessage))
                {
                    return StatusCode(400, new ApiResponse<string>(duplicateMessage, false));
                }
                _baseRepository.Update(entity);
                await _unitOfWork.Complete();

                var updatedEntity = entity.Adapt<TDto>();
                return StatusCode(200, new ApiResponse<TDto>(updatedEntity));
            }
            catch (Exception ex)
            {
                message = "An error occurred while processing your request";
                return StatusCode(500, new ApiResponse<string>(message, false, ex));
            }
        }
        [HttpDelete("[action]/{id}")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public virtual async Task<IActionResult> Delete(int id)
        {
            string message = string.Empty;
            var entity = await WriteQuery().FirstOrDefaultAsync(x => x.Id == id);
            if (entity is null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"Id : {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            try
            {
                _baseRepository.Delete(entity);
                await _unitOfWork.Complete();
                return Ok(new ApiResponse<string>(_localization[JsonKey.deleteSucess], true));
            }
            catch (Exception ex)
            {
                message = "An error occurred while processing your request";
                return StatusCode(500, new ApiResponse<string>(message, false, ex));
            }
        }
        #endregion
        private async Task<string?> CheckForDuplicateValues(T entity)
        {
            if (entity is IUniqueChecker<T> uniqueChecker)
            {
                return await uniqueChecker.CheckForDuplicates(_baseRepository, _localization);
            }
            return null;
        }
    }
}
