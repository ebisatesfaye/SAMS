using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SAMS.Application.Exceptions;
using SAMS.Core.DTOs;

namespace SAMS.API.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
        catch (AppException ex)
        {
            _logger.LogWarning(ex, "Handled application exception ({StatusCode}): {Message}", ex.StatusCode, ex.Message);
            await WriteErrorResponseAsync(context, ex.StatusCode, ex.Message, ex.Errors);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database update error while processing request {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteErrorResponseAsync(
                context,
                StatusCodes.Status409Conflict,
                "Database constraint or persistence error occurred.",
                new[] { "A database integrity rule prevented this operation." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing request {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteErrorResponseAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "An unexpected internal server error occurred.",
                Array.Empty<string>());
        }
    }

    private static async Task WriteErrorResponseAsync(
        HttpContext context,
        int statusCode,
        string message,
        IReadOnlyCollection<string> errors)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = ApiResponse<object>.Fail(message, errors);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
