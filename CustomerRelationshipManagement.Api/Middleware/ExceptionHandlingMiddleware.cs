using CustomerRelationshipManagement.Core.Exceptions;
using System.Text.Json;

namespace CustomerRelationshipManagement.Api.Middleware
{
    /// <summary>
    /// Глобальная обработка исключений
    /// </summary>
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
            _logger.LogError(exception, "An unhandled exception occurred");

            var response = context.Response;
            response.ContentType = "application/json";

            object errorResponse;
            int statusCode;

            switch (exception)
            {
                case EntityNotFoundException notFoundEx:
                    statusCode = StatusCodes.Status404NotFound;
                    errorResponse = new ErrorResponse
                    {
                        Message = notFoundEx.Message,
                        Type = "EntityNotFound",
                        Timestamp = DateTime.UtcNow,
                        Details = new { EntityName = notFoundEx.EntityName, EntityId = notFoundEx.EntityId }
                    };
                    break;

                case DuplicateEntityException dupEx:
                    statusCode = StatusCodes.Status409Conflict;
                    errorResponse = new ErrorResponse
                    {
                        Message = dupEx.Message,
                        Type = "DuplicateEntity",
                        Timestamp = DateTime.UtcNow,
                        Details = new { EntityName = dupEx.EntityName }
                    };
                    break;

                case SchemaValidationException validationEx:
                    statusCode = StatusCodes.Status400BadRequest;
                    errorResponse = new ValidationErrorResponse
                    {
                        Message = validationEx.Message,
                        Type = "ValidationError",
                        Timestamp = DateTime.UtcNow,
                        ValidationErrors = validationEx.ValidationErrors
                    };
                    break;

                case UnauthorizedAccessException:
                    statusCode = StatusCodes.Status401Unauthorized;
                    errorResponse = new ErrorResponse
                    {
                        Message = exception.Message,
                        Type = "Unauthorized",
                        Timestamp = DateTime.UtcNow
                    };
                    break;

                default:
                    statusCode = StatusCodes.Status500InternalServerError;
                    errorResponse = new ErrorResponse
                    {
                        Message = "Internal server error",
                        Type = "InternalServerError",
                        Timestamp = DateTime.UtcNow
                    };
                    break;
            }

            response.StatusCode = statusCode;
            var json = JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            });
            await response.WriteAsync(json);
        }
    }

    /// <summary>
    /// Базовый ответ с ошибкой
    /// </summary>
    public class ErrorResponse
    {
        public string Message { get; set; }
        public string Type { get; set; }
        public DateTime Timestamp { get; set; }
        public object Details { get; set; }
    }

    /// <summary>
    /// Ответ с ошибками валидации
    /// </summary>
    public class ValidationErrorResponse : ErrorResponse
    {
        public List<string> ValidationErrors { get; set; }
    }
}