using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using YouTubeStats.Api;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Options;
using YouTubeStats.Api.Services;
using YouTubeStats.Api.Services.YouTube;

var builder = WebApplication.CreateBuilder(args);

// 1) Configuración (las claves vienen de user-secrets o variables de entorno)
builder.Services.Configure<YouTubeOptions>(builder.Configuration.GetSection(YouTubeOptions.SectionName));
builder.Services.Configure<SnapshotOptions>(builder.Configuration.GetSection(SnapshotOptions.SectionName));
builder.Services.Configure<GoogleOAuthOptions>(builder.Configuration.GetSection(GoogleOAuthOptions.SectionName));

// 2) Base de datos (SQL Server). Para PostgreSQL: UseNpgsql(...) con el paquete Npgsql.EntityFrameworkCore.PostgreSQL
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3) Clientes HTTP
// 3a) YouTube Data API v3 (datos públicos, con API key)
builder.Services.AddHttpClient<IYouTubeApiService, YouTubeApiService>(client =>
{
    var baseUrl = builder.Configuration[$"{YouTubeOptions.SectionName}:BaseUrl"] ?? "https://www.googleapis.com/youtube/v3/";
    client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
// 3b) OAuth de Google y YouTube Analytics API v2 (datos privados de tu canal)
builder.Services.AddHttpClient<IYouTubeOAuthService, YouTubeOAuthService>(client =>
    client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient<IYouTubeAnalyticsClient, YouTubeAnalyticsClient>(client =>
{
    client.BaseAddress = new Uri("https://youtubeanalytics.googleapis.com/v2/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// 4) Servicios de la aplicación
builder.Services.AddScoped<IChannelSyncService, ChannelSyncService>();
builder.Services.AddScoped<IViralShortsService, ViralShortsService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddScoped<IGrowthService, GrowthService>();
builder.Services.AddScoped<ITrendsService, TrendsService>();
builder.Services.AddScoped<IAudienceService, AudienceService>();

// 5) Sincronización automática en segundo plano (fotos para "En crecimiento" y "Muertos")
builder.Services.AddSingleton<SnapshotStatus>();
builder.Services.AddHostedService<SnapshotWorker>();

// 6) Caché en memoria (estado temporal del login con Google) y cifrado de los tokens
builder.Services.AddMemoryCache();
builder.Services.AddDataProtection().SetApplicationName("YouTubeStats.Api");

// 7) CORS: el front de Angular corre en otro origen (http://localhost:4200)
//    y el navegador solo le deja llamar a la API si la API lo autoriza.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:4200"];
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

// 8) API
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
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
app.UseCors("Frontend");            // antes de MapControllers
app.MapControllers();

app.Run();