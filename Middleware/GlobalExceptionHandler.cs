using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace UTS_IF133.Middleware;

/// <summary>
/// Penanganan exception terpusat: detail lengkap hanya ke log server,
/// client hanya menerima ProblemDetails generik + traceId.
/// </summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetails;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetails)
    {
        _logger = logger;
        _problemDetails = problemDetails;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Log lengkap (termasuk stack trace) hanya di sisi server
        _logger.LogError(exception,
            "Unhandled exception. TraceId={TraceId} Method={Method} Path={Path}",
            httpContext.TraceIdentifier, httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Terjadi kesalahan pada server",
                Detail = "Terjadi kesalahan internal. Silakan coba lagi atau hubungi administrator dengan menyertakan traceId."
            }
        });
    }
}
