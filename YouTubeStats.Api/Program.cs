using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using YouTubeStats.Api;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Options;
using YouTubeStats.Api.Services;
using YouTubeStats.Api.Services.YouTube;

var builder = WebApplication.CreateBuilder(args);

// 1) Configuración de YouTube (ApiKey viene de user-secrets o variables de entorno)
builder.Services.Configure<YouTubeOptions>(builder.Configuration.GetSection(YouTubeOptions.SectionName));

// 2) Base de datos (SQL Server). Para PostgreSQL: UseNpgsql(...) con el paquete Npgsql.EntityFrameworkCore.PostgreSQL
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3) Cliente HTTP tipado para YouTube Data API v3
builder.Services.AddHttpClient<IYouTubeApiService, YouTubeApiService>(client =>
{
    var baseUrl = builder.Configuration[$"{YouTubeOptions.SectionName}:BaseUrl"] ?? "https://www.googleapis.com/youtube/v3/";
    client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// 4) Servicios de la aplicación
builder.Services.AddScoped<IChannelSyncService, ChannelSyncService>();
builder.Services.AddScoped<IViralShortsService, ViralShortsService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();

// 5) API
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ErrorHandler>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar  → interfaz para probar la API

    app.UseSwaggerUI(options =>     // /swagger → Swagger UI sobre el documento OpenAPI nativo
    {
        options.SwaggerEndpoint("/openapi/v1.json", "YouTubeStats API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();