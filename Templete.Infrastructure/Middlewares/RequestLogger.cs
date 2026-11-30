using Microsoft.Extensions.DependencyInjection;
using System.Text;
using Templete.Domain.Entities.Logges;
using Templete.Infrastructure.DataConfig;

namespace Templete.Infrastructure.Middlewares
{
    public class RequestLogger
    {
        private readonly RequestDelegate _next;
        private readonly IServiceProvider _serviceProvider;

        public RequestLogger(RequestDelegate next,
                                        IServiceProvider serviceProvider)
        {
            _next = next;
            _serviceProvider = serviceProvider;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var request = context.Request;
            if (request.Path.StartsWithSegments("/api/public/orders")
                || (HttpMethods.IsPut(request.Method) &&
                    request.Path.StartsWithSegments("/api/courier/location", out var remainder) &&
                    (!remainder.HasValue || remainder == "/")))
            {
                await _next(context);
                return;
            }

            // Log request method and headers
            var sensitiveBody = request.Path.StartsWithSegments("/api/Authentication")
                || request.Path.StartsWithSegments("/api/Users")
                || request.Path.StartsWithSegments("/api/courier/location");
            var requestId = Guid.NewGuid().ToString();
            context.Items["RequestId"] = requestId;

            var requestLog = new RequestLog
            {
                Method = request.Method,
                URL = $"{request.Path.Value}",
                RequestGuid = requestId,
                Time = DateTime.Now,
            };

            // prepare headers
            StringBuilder headers = new StringBuilder();
            foreach (var header in request.Headers)
            {
                if (header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase)
                    || header.Key.Equals("Cookie", StringComparison.OrdinalIgnoreCase))
                    continue;
                headers.AppendLine($"{header.Key}: {header.Value}");
            }

            requestLog.Headers = headers.ToString();

            requestLog.Querystring = request.QueryString.Value;

            if (!sensitiveBody && !HttpMethods.IsGet(request.Method))
            {
                // prepare body
                context.Request.EnableBuffering();
                using (var reader = new StreamReader(context.Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
                {
                    requestLog.Body = await reader.ReadToEndAsync();
                    context.Request.Body.Position = 0; // Reset the request body stream position so the next middleware can read it
                }
            }

            using (var scope = _serviceProvider.CreateScope())
            {
                var dbContext = (TempleteContext)scope.ServiceProvider.GetService(typeof(TempleteContext));

                dbContext.RequestLogs.Add(requestLog);
                dbContext.SaveChanges();
            }

            // Call the next middleware in the pipeline
            await _next(context);
        }
    }
}
