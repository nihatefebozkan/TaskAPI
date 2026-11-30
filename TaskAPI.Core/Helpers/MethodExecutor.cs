using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;

namespace TaskAPI.Core.Helpers
{
    public static class MethodExecutor
    {
        private const string ExceptionLoggedKey = "TaskAPI.ExceptionLogged";

        public static async Task<T> ExecuteAsync<T>(Func<Task<T>> operation, ILogger logger, IHttpContextAccessor httpContextAccessor, string operationName)
        {
            var httpContext = httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No active HTTP request found");

            try
            {
                logger.LogInformation("{operationName} started at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);

                var result = await operation();

                logger.LogInformation("{operationName} completed successfully at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);

                return result;
            }
            catch (OperationCanceledException) when (httpContext.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (ArgumentException ex)
            {
                LogException(ex, logger, httpContext, operationName);
                throw;
            }
            catch (TaskApiException ex)
            {
                LogException(ex, logger, httpContext, operationName);
                throw;
            }
            catch (Exception ex)
            {
                var exception = new TaskApiException(ErrorCodes.InternalServerError, $"{operationName} could not be completed.", 500, ex);

                LogException(exception, logger, httpContext, operationName);

                throw exception;
            }
        }

        public static T Execute<T>(Func<T> operation, ILogger logger, IHttpContextAccessor httpContextAccessor, string operationName)
        {
            var httpContext = httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No active HTTP request found");

            try
            {
                logger.LogInformation("{operationName} started at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);

                var result = operation();

                logger.LogInformation("{operationName} completed successfully at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);

                return result;
            }
            catch (OperationCanceledException) when (httpContext.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogException(ex, logger, httpContext, operationName);
                throw;
            }
        }

        public static async Task RunAsync(Func<Task> operation, ILogger logger, IHttpContextAccessor httpContextAccessor, string operationName)
        {
            var httpContext = httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No active HTTP request found");

            try
            {
                logger.LogInformation("{operationName} started at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);

                await operation();

                logger.LogInformation("{operationName} completed successfully at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);
            }
            catch (OperationCanceledException) when (httpContext.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogException(ex, logger, httpContext, operationName);
                throw;
            }
        }

        public static void Run(Action operation, ILogger logger, IHttpContextAccessor httpContextAccessor, string operationName)
        {
            var httpContext = httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No active HTTP request found");

            try
            {
                logger.LogInformation("{operationName} started at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);

                operation();

                logger.LogInformation("{operationName} completed successfully at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);
            }
            catch (OperationCanceledException) when (httpContext.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogException(ex, logger, httpContext, operationName);
                throw;
            }
        }

        private static void LogException(Exception exception, ILogger logger, HttpContext httpContext, string operationName)
        {
            if (exception is TaskApiException apiException)
                apiException.errorModel.CorrelationId = httpContext.TraceIdentifier;

            Exception? currentException = exception;

            while (currentException != null)
            {
                if (currentException.Data[ExceptionLoggedKey] is true)
                {
                    exception.Data[ExceptionLoggedKey] = true;
                    return;
                }

                currentException = currentException.InnerException;
            }

            var statusCode = exception switch
            {
                TaskApiException taskApiException => taskApiException.errorModel.StatusCode,
                BadHttpRequestException badRequest => badRequest.StatusCode,
                ArgumentException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };

            if (statusCode >= 400 && statusCode < 500)
            {
                logger.LogWarning(exception, "{operationName} rejected at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);
            }
            else
            {
                logger.LogError(exception, "{operationName} failed at {Method} {Path} at {time}. CorrelationId: {CorrelationId}", operationName, httpContext.Request.Method, httpContext.Request.Path, DateTime.UtcNow, httpContext.TraceIdentifier);
            }

            exception.Data[ExceptionLoggedKey] = true;
        }
    }
}