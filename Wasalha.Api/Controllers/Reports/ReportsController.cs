using Microsoft.AspNetCore.Authorization;
using Templete.Application.Services;

namespace Wasalha.Api.Controllers.Reports
{
    [Route("api/[controller]")]
    [ApiController]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class ReportsController : ControllerBase
    {
        private const string FinanceRoles = AppRoles.Admin + "," + AppRoles.Accountant;
        #region Propertries
        private readonly IReportService _reportService;
        private readonly IBaseRepository<Business> _businesses;

        public ReportsController(IReportService reportService, IBaseRepository<Business> businesses)
        {
            _reportService = reportService;
            _businesses = businesses;
        }
        #endregion

        #region Actions
        [HttpPost("[action]")]
        [Authorize(Roles = FinanceRoles + "," + AppRoles.Merchant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetBusinessSalesReport([FromQuery] BusinessSalesReportRequestDto request)
        {
            var merchantId = CanReadAll ? null : User.GetUserId();
            if (!CanReadAll && merchantId is null) return Forbid();
            if (!ValidPeriod(request.From, request.To)) return InvalidPeriod();
            if (!await _businesses.AsQueryable(business => business.Id == request.BusinessId &&
                    (merchantId == null || business.MerchantId == merchantId)).AnyAsync())
                return NotFound();

            var report = await _reportService.GetBusinessSalesReportAsync(request, merchantId);

            return Ok(report);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = FinanceRoles)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetCompanyProfitReport([FromQuery] CompanyProfitRequestDto request)
        {
            if (!ValidPeriod(request.From, request.To)) return InvalidPeriod();
            var report = await _reportService.GetCompanyProfitReportAsync(request);

            return Ok(report);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = FinanceRoles + "," + AppRoles.Merchant)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetMerchantReport([FromQuery] MerchantReportRequestDto request)
        {
            if (!CanReadAll && User.GetUserId() != request.MerchantId) return Forbid();
            if (!ValidPeriod(request.From, request.To)) return InvalidPeriod();
            var report = await _reportService.GetMerchantReportAsync(request);
            return StatusCode(report.StatusCode, report);
        }

        [HttpPost("[action]")]
        [Authorize(Roles = FinanceRoles + "," + AppRoles.Delivery)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetDriverReport([FromQuery] DriverReportRequestDto request)
        {
            if (!CanReadAll && User.GetUserId() != request.DriverId) return Forbid();
            if (!ValidPeriod(request.From, request.To)) return InvalidPeriod();
            var report = await _reportService.GetDriverReportAsync(request);
            return StatusCode(report.StatusCode, report);
        }
        #endregion

        private bool CanReadAll => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Accountant);

        private static bool ValidPeriod(DateTime from, DateTime to) => from != default && to >= from;

        private IActionResult InvalidPeriod() => BadRequest(new { message = "اختار تاريخ بداية ونهاية صحيحين." });
    }
}
