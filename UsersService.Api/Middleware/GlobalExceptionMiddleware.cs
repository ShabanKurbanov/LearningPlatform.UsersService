using System.Net;
using System.Text.Json;
using UsersService.Domain.Exceptions;

namespace UsersService.Api.Middleware
{
    // ──────────────────────────────────────────────────────────────────────────
    //  ПАТТЕРН: Middleware Pipeline (Chain of Responsibility)
    //  Централизованная обработка исключений — не нужно try/catch в каждом контроллере.
    // ──────────────────────────────────────────────────────────────────────────

    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next   = next;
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
                _logger.LogError(ex, "Необработанное исключение");
                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            var (status, title) = ex switch
            {
                NotFoundException   => (HttpStatusCode.NotFound,            "Не найдено"),
                ForbiddenException  => (HttpStatusCode.Forbidden,           "Доступ запрещён"),
                DomainException     => (HttpStatusCode.BadRequest,          "Ошибка бизнес-логики"),
                InvalidOperationException => (HttpStatusCode.BadRequest,    "Некорректный запрос"),
                _                   => (HttpStatusCode.InternalServerError, "Внутренняя ошибка сервера"),
            };

            context.Response.ContentType = "application/json";
            context.Response.StatusCode  = (int)status;

            var body = JsonSerializer.Serialize(new
            {
                status = (int)status,
                title,
                detail = ex.Message,
            });

            return context.Response.WriteAsync(body);
        }
    }
}
