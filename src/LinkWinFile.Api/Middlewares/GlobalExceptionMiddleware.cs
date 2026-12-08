using System.Text.Json;
using LinkWinFile.Dtos;

namespace LinkWinFile.Api.Middlewares;

public class GlobalExceptionMiddleware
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
        catch (BusinessException ex)
        {
            _logger.LogWarning(ex, "BusinessException: {Message}", ex.Message);
            await Write(context, ex.Code, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            await Write(context, 500, "服务器内部错误");
        }
    }

    static async Task Write(HttpContext context, int code, string message)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = code is 404 ? 404 : 200;
        var body = JsonSerializer.Serialize(new ApiResult
        {
            Code = code,
            Message = message,
            TraceId = context.TraceIdentifier
        }, JsonOptions);
        await context.Response.WriteAsync(body);
    }
}
