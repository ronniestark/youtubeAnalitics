using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using YouTubeStats.Api.Services.YouTube;

namespace YouTubeStats.Api;

/// <summary>Convierte excepciones conocidas en respuestas HTTP claras (ProblemDetails).</summary>
public class ErrorHandler(ILogger<ErrorHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "No encontrado"),
            YouTubeAuthRequiredException => (StatusCodes.Status401Unauthorized, "Conecta tu cuenta de YouTube"),
            YouTubeApiException => (StatusCodes.Status502BadGateway, "Error al consultar YouTube"),
            InvalidOperationException => (StatusCodes.Status500InternalServerError, "Configuración incompleta"),
            _ => (StatusCodes.Status500InternalServerError, "Error inesperado")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(ex, "Error no controlado");

        ctx.Response.StatusCode = status;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = ex.Message
        }, ct);
        return true;
    }
}