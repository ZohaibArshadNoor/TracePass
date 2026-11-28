using System.Text.Json;
using TracePass.Domain.Exceptions;

namespace TracePass.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DomainRuleException ex)
        {
            _logger.LogWarning(ex, "Domain rule violation {Code}: {Message}", ex.Code, ex.Message);
            await WriteJsonErrorAsync(context, StatusCodes.Status400BadRequest, ex.Code, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Forbidden access: {Message}", ex.Message);
            await WriteJsonErrorAsync(context, StatusCodes.Status403Forbidden, "FORBIDDEN", ex.Message);
        }
    }

    private static async Task WriteJsonErrorAsync(
        HttpContext context,
        int statusCode,
        string code,
        string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new
        {
            code,
            message
        });

        await context.Response.WriteAsync(payload);
    }
}
