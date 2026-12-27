using Infrastructure.Imaging;
using Infrastructure.Instagram;
using Infrastructure.Persistence;
using Infrastructure.Storage;
using Infrastructure.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using MetaService.Services;
using Service.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddResponseCaching();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("public", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});
builder.Services.AddTransient<IInstagramService, InstagramService>();
builder.Services.AddScoped<IAlbumStore, AlbumStore>();
builder.Services.AddScoped<IAlbumQueryService, AlbumQueryService>();
builder.Services.AddTransient<ITelegramService, TelegramService>();

builder.Services.Configure<InstagramOptions>(
    builder.Configuration.GetSection("Instagram"));

builder.Services.AddHttpClient<InstagramClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Instagram:BaseUrl"]!);
});

builder.Services.Configure<TelegramOptions>(
    builder.Configuration.GetSection("Telegram"));

builder.Services.AddHttpClient<ITelegramClient, TelegramClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Telegram:BaseUrl"]!);
});

var connectionString = builder.Configuration.GetConnectionString("SyDatabase");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = $"Data Source={Path.Combine(AppContext.BaseDirectory, "sy.db")}";
}

SqliteDatabaseFile.EnsureDirectory(connectionString);
builder.Services.AddDbContext<SyDbContext>(options => options.UseSqlite(connectionString));

var photoStorageRoot = builder.Configuration["Telegram:PhotoStoragePath"];
if (string.IsNullOrWhiteSpace(photoStorageRoot))
{
    photoStorageRoot = Path.Combine(AppContext.BaseDirectory, "photo-storage");
}

builder.Services.AddSingleton<IPhotoStorage>(new LocalPhotoStorage(photoStorageRoot));
builder.Services.AddSingleton<IPhotoProcessor, SkiaPhotoProcessor>();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

if (allowedOrigins.Length == 0 && builder.Environment.IsDevelopment())
{
    allowedOrigins = new[]
    {
        "http://localhost:3420",
        "http://localhost:5173",
        "https://localhost:3420",
        "https://localhost:5173"
    };
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins);
        }
        else
        {
            policy.SetIsOriginAllowed(_ => false);
        }

        policy.AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<SyDbContext>().Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowReact");
app.UseResponseCaching();
app.UseRateLimiter();
app.UseAuthorization();
app.MapGet("/healthz", () => Results.Ok(new { status = "healthy" }))
    .AllowAnonymous();
app.MapControllers().RequireRateLimiting("public");
app.Run();
