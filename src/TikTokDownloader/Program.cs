using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TikTokDownloader.Data;
using TikTokDownloader.Middleware;
using TikTokDownloader.Models;
using TikTokDownloader.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configure Storage Settings
builder.Services.Configure<StorageSettings>(
    builder.Configuration.GetSection(StorageSettings.SectionName));

// Add Health Checks
builder.Services.AddHealthChecks();

// Swagger configuration
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TikTok Video Downloader API",
        Version = "v1",
        Description = "API for downloading TikTok videos without watermark, with download history, batch download support, and server-side file storage",
        Contact = new OpenApiContact
        {
            Name = "TikTok Downloader",
            Url = new Uri("https://github.com")
        }
    });

    // Include XML comments if available
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=tiktok.db"));

// HttpClient for services
builder.Services.AddHttpClient<ITikTokService, TikTokService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Services
builder.Services.AddScoped<ITikTokService, TikTokService>();
builder.Services.AddScoped<IDownloadHistoryService, DownloadHistoryService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

// CORS - Configure with environment-aware origins
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:3000", "http://localhost:5000", "http://localhost:5001" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("Production", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .WithMethods("GET", "POST", "DELETE")
              .WithHeaders("Content-Type", "Authorization")
              .SetPreflightMaxAge(TimeSpan.FromSeconds(86400));
    });

    // Development policy - allow all
    options.AddPolicy("Development", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Use global exception handler (must be first)
app.UseGlobalExceptionHandler();

// Health check endpoint
app.MapHealthChecks("/health");

// Create database if not exists
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();
}

// Enable Swagger UI
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "TikTok Downloader API v1");
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "TikTok Downloader API";
});

// HTTPS redirection (only in production)
if (app.Environment.IsProduction())
{
    app.UseHttpsRedirection();
}

// Use appropriate CORS policy based on environment
app.UseCors(app.Environment.IsDevelopment() ? "Development" : "Production");

// Static files and SPA
app.UseStaticFiles();

// Map API controllers
app.MapControllers();

// Web UI route
app.MapControllerRoute(
    name: "web",
    pattern: "web",
    defaults: new { controller = "Home", action = "Index" });

// Serve index.html for /web route
app.MapGet("/web", async context =>
{
    context.Response.ContentType = "text/html";
    await context.Response.SendFileAsync(Path.Combine(app.Environment.WebRootPath, "index.html"));
});

app.Run();
