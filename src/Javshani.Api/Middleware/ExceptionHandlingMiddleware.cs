namespace Javshani.Api.Middleware;

using System.Text.Json;
using Javshani.Common.Exceptions;
using Javshani.Common.Models;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message, errors) = exception switch
        {
            ValidationException ve => (422, ve.Message, ve.Errors),
            NotFoundException nf => (404, nf.Message, (Dictionary<string, string>?)null),
            ConflictException ce => (409, ce.Message, null),
            UnauthorizedException ue => (401, ue.Message, null),
            ForbiddenException fe => (403, fe.Message, null),
            BusinessException be => (be.StatusCode, be.Message, null),
            _ => (500, "სერვერის შეცდომა", (Dictionary<string, string>?)null)
        };

        if (statusCode == 500)
            _logger.LogError(exception, "Unhandled exception");
        else
            _logger.LogWarning("Business exception: {Message}", exception.Message);

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var response = ApiResponse<object>.Fail(message, errors);
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        await context.Response.WriteAsync(json);
    }
}
