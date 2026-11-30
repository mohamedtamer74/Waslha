using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Templete.Domain.Entities.Bases;
using Templete.Domain.Entities.Logges;
using Templete.Infrastructure.DataConfig;

namespace Templete.Domain.Middlewares
{
    public class DefaultExLogger
    {
        private readonly RequestDelegate _next;
        private readonly IServiceProvider _serviceProvider;

        public DefaultExLogger(RequestDelegate next, IServiceProvider serviceProvider)
        {
            _next = next;
            _serviceProvider = serviceProvider;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<TempleteContext>();
                try
                {
                    await _next(context);
                }
                catch (Exception ex)
                {
                    await LogExceptionAsync(dbContext, ex, context);

                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    context.Response.ContentType = "application/json";
                    var apiResponse = new ApiResponse<string>(ex.Message, false);
                    var jsonResponse = JsonConvert.SerializeObject(apiResponse);
                    await context.Response.WriteAsync(jsonResponse);
                }
            }
        }

        private async Task LogExceptionAsync(TempleteContext dbContext, Exception ex, HttpContext context)
        {
            var _request = context.Request;
            var requestId = context.Items["RequestId"]?.ToString();

            var exceptionLog = new ExcptionLog
            {
                RequestGuid = requestId,
                ExceptionMessage = ex.Message,
                StackTrace = ex.StackTrace,
                Timestamp = DateTime.UtcNow,
                Path = _request.Path,
                Method = context.Request.Method,
                IPAddress = context.Connection.RemoteIpAddress?.ToString(),
            };

            dbContext.ExcptionLogs.Add(exceptionLog);
            await dbContext.SaveChangesAsync();
        }


    }
}
