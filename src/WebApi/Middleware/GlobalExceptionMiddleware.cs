using System.Text.Json;
using CarStop.Application.Common.Models;
using CarStop.Domain.Common;

namespace CarStop.WebApi.Middleware;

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
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug("Request {Method} {Path} was cancelled by the client.", context.Request.Method, context.Request.Path);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            _logger.LogWarning(exception, "Response already started; cannot write standardized JSON error payload.");
            throw exception;
        }

        var (statusCode, message) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning("Handled domain/request error ({StatusCode}) on {Method} {Path}: {Message}",
                statusCode, context.Request.Method, context.Request.Path, message);
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var payload = new ErrorMessageResponse(message);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }

    public static (int StatusCode, string Message) MapException(Exception exception) => exception switch
    {
        DomainException domainEx => (NormalizeStatusCode(domainEx.StatusCode), domainEx.Message),
        UnauthorizedAccessException unauthorizedEx => (
            StatusCodes.Status401Unauthorized,
            string.IsNullOrWhiteSpace(unauthorizedEx.Message) ? "Não autorizado." : unauthorizedEx.Message),
        KeyNotFoundException notFoundEx => (
            StatusCodes.Status404NotFound,
            string.IsNullOrWhiteSpace(notFoundEx.Message) ? "Recurso não encontrado." : notFoundEx.Message),
        BadHttpRequestException badHttpEx => (
            StatusCodes.Status400BadRequest,
            string.IsNullOrWhiteSpace(badHttpEx.Message) ? "Requisição inválida." : badHttpEx.Message),
        ArgumentException argEx => (
            StatusCodes.Status400BadRequest,
            string.IsNullOrWhiteSpace(argEx.Message) ? "Parâmetro inválido." : argEx.Message),
        FormatException fmtEx => (
            StatusCodes.Status400BadRequest,
            string.IsNullOrWhiteSpace(fmtEx.Message) ? "Formato inválido." : fmtEx.Message),
        _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor.")
    };

    private static int NormalizeStatusCode(int statusCode) => statusCode switch
    {
        400 or 401 or 403 or 404 or 408 or 409 or 422 or 500 or 501 or 503 => statusCode,
        >= 400 and < 600 => statusCode,
        _ => StatusCodes.Status500InternalServerError
    };
}
