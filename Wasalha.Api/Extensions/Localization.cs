using Microsoft.AspNetCore.Localization;
using System.Globalization;
using Templete.Application.Localization;

namespace Wasalha.Api.Extensions
{
    public static class Localization
    {

        public static IServiceCollection AddJsonLocalization(this IServiceCollection Service)
        {
            Service.AddSingleton<IStringLocalizerFactory, JsonStringLocalizerFactory>();
            Service.Configure<RequestLocalizationOptions>(options =>
            {
                var supportedCultures = new[]
                {
                        new CultureInfo("en-US"),
                        new CultureInfo("ar-EG")
                    };
                options.DefaultRequestCulture = new RequestCulture(culture: supportedCultures[0]);
                options.SupportedCultures = supportedCultures;
                options.SupportedUICultures = supportedCultures;
            });
            return Service;
        }

    }
}
