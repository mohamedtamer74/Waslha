using Templete.Application.Services;
using Templete.Infrastructure.DataConfig;
using Templete.Infrastructure.Repositories;

namespace Wasalha.Api.Extensions
{
    public static class InfrastractureServiceExtensions
    {

        public static IServiceCollection AddInfrastractureService(this IServiceCollection services)
        {
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
            services.AddScoped(typeof(IImageServices), typeof(ImageServices));
            services.AddScoped(typeof(IFcmServices), typeof(FcmServices));
            services.AddScoped<IUserQueryService, UserQueryService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IFinancialService, FinancialService>();
            services.AddScoped<SettlementService>();
            services.AddScoped<IOrderStatusService, OrderStatusService>();
            services.AddScoped<IReportService, ReportService>();
            var mappingConfig = TypeAdapterConfig.GlobalSettings;
            mappingConfig.Scan(AppDomain.CurrentDomain.GetAssemblies());
            services.AddSingleton<IMapper>(new Mapper(mappingConfig));

            return services;
        }

    }
}
