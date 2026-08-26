using System.Net;
using System.Text.Json;
using SmartTaskManagement.Application.Common;
using SmartTaskManagement.Application.Exceptions;

namespace SmartTaskManagement.API.Middleware;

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
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception ex)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, message, errors) = ex switch
        {
            NotFoundException => (HttpStatusCode.NotFound, ex.Message, (List<string>?)null),
            ForbiddenException => (HttpStatusCode.Forbidden, ex.Message, null),
            ConflictException => (HttpStatusCode.Conflict, ex.Message, null),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, ex.Message, null),
            ValidationAppException vex => (HttpStatusCode.BadRequest, "Validation failed",
                vex.Errors.SelectMany(e => e.Value).ToList()),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.", null)
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(ex, "Unhandled exception");
        else
            _logger.LogWarning(ex, "Handled exception: {Message}", ex.Message);

        context.Response.StatusCode = (int)statusCode;
        var response = ApiResponse<object>.Fail(message, errors);
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
