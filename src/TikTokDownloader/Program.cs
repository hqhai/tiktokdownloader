using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TikTokDownloader.Data;
using TikTokDownloader.Models;
using TikTokDownloader.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configure Storage Settings
builder.Services.Configure<StorageSettings>(
    builder.Configuration.GetSection(StorageSettings.SectionName));

// Swagger configuration
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TikTok Video Downloader API",
        Version = "v1",
        Description = "API tải video TikTok không watermark với lịch sử download, hỗ trợ batch download và lưu file vào server",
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

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Create database if not exists
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();
}

// Enable Swagger UI (always enabled)
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "TikTok Downloader API v1");
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "TikTok Downloader API";
});

app.UseHttpsRedirection();
app.UseCors("AllowAll");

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
