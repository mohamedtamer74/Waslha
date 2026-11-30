namespace Templete.Application.Services;

public interface IReportService
{
    Task<BusinessSalesReportDto?> GetBusinessSalesReportAsync(BusinessSalesReportRequestDto request, int? merchantId = null);
    Task<CompanyProfitDto> GetCompanyProfitReportAsync(CompanyProfitRequestDto request);
    Task<ApiResponse<MerchantReportDto>> GetMerchantReportAsync(MerchantReportRequestDto request);
    Task<ApiResponse<DriverReportDto>> GetDriverReportAsync(DriverReportRequestDto request);
}
