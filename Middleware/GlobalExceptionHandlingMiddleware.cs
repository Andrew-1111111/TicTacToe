using System.Net;
using System.Text.Json;
using TicTacToe.Data;
using TicTacToe.Services;

namespace TicTacToe.Middleware;

public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlingMiddleware> logger)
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
            _logger.LogError(ex, "Необработанное исключение: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(
        HttpContext context,
        Exception exception)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var response = new
        {
            error = new
            {
                message = "Произошла внутренняя ошибка сервера",
                details = exception.Message,
                timestamp = DateTime.UtcNow
            }
        };

        // Логируем ошибку в базу данных
        try
        {
            using var scope = context.RequestServices.CreateScope();
            var gameService = scope.ServiceProvider.GetRequiredService<GameService>();
            var userId = context.User?.Identity?.Name != null 
                ? long.TryParse(context.User.Identity.Name, out var id) ? id : (long?)null 
                : null;

            await gameService.LogErrorAsync(
                userId,
                exception.Message,
                exception.StackTrace,
                $"HTTP {context.Request.Method} {context.Request.Path}");
        }
        catch
        {
            // Игнорируем ошибки логирования
        }

        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(jsonResponse);
    }
}
