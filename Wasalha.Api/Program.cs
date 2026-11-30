using Microsoft.Extensions.FileProviders;
using System.Threading.RateLimiting;
using Templete.Domain.Middlewares;
using Templete.Infrastructure.DataConfig;
using Templete.Infrastructure.Middlewares;
using Wasalha.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.Configure<JwtConfig>(builder.Configuration.GetSection("JWT"));
builder.Services.Configure<FcmSettings>(builder.Configuration.GetSection("Fcm"));

var connection = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<TempleteContext>(
    options => options.UseSqlServer(connection)
    );

// config IfileProfider
builder.Services.AddSingleton<IFileProvider>(new PhysicalFileProvider(
    Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddLocalization();
builder.Services.AddJwtIdentity(builder.Configuration)
    .AddInfrastractureService()
    .AddSwaggerDocumentation()
    .AddJsonLocalization();



builder.Services.AddControllers();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("PublicOrderSubmission", context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ =>
            new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));
});
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
    app.UseSwaggerGenForDevelopment();
else
    app.UseSwaggerGen();


app.UseRequestLocalization();
app.UseMiddleware<RequestLogger>();
app.UseMiddleware<DefaultExLogger>();
app.DefaultDataSeeding();
app.UseCors("AllowAll");
app.UseRateLimiter();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
