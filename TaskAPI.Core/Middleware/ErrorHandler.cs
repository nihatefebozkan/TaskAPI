using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Models;


namespace TaskAPI.Core.Middleware
{
    public class ErrorHandler(RequestDelegate next, ILogger<ErrorHandler> logger)
    {
        private const string ExceptionLoggedKey = "TaskAPI.ExceptionLogged";

        public async Task Invoke(HttpContext context)
        {
            try
            {
                await next(context);

            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                return;
            }
            catch (ArgumentException ex)
            {
                LogException(ex, context, StatusCodes.Status400BadRequest);

                if (context.Response.HasStarted)
                    throw;

                context.Response.StatusCode = StatusCodes.Status400BadRequest; // Set the response status code to 400 Bad Request
                context.Response.ContentType = "application/json"; // Set the response content type to JSON
                var code = ErrorCodes.BadRequest;
                var error = new ErrorModel(code, ex.Message, StatusCodes.Status400BadRequest);
                error.CorrelationId = context.TraceIdentifier;
                var response = new ResponseModel<object> { Success = false, Result = (object?)null, Error = error };
                await context.Response.WriteAsJsonAsync(response, cancellationToken: context.RequestAborted);
            }
            catch (TaskApiException ex)
            {
                LogException(ex, context, ex.errorModel.StatusCode);

                if (context.Response.HasStarted)
                    throw;

                context.Response.StatusCode = ex.errorModel.StatusCode; // Set the response status code to the one specified in the exception
                context.Response.ContentType = "application/json"; // Set the response content type to JSON
                var error = ex.errorModel;
                error.CorrelationId = context.TraceIdentifier;
                var response = new ResponseModel<object> { Success = false, Result = (object?)null, Error = error };
                await context.Response.WriteAsJsonAsync(response, cancellationToken: context.RequestAborted);
            }
            catch (Exception ex)
            {
                LogException(ex, context, StatusCodes.Status500InternalServerError);

                if (context.Response.HasStarted)
                    throw;

                context.Response.StatusCode = StatusCodes.Status500InternalServerError; // Set the response status code to 500 Internal Server Error
                context.Response.ContentType = "application/json"; // Set the response content type to JSON
                var error = new ErrorModel(ErrorCodes.InternalServerError, "Internal Server Error", StatusCodes.Status500InternalServerError);
                error.CorrelationId = context.TraceIdentifier;
                var response = new ResponseModel<object> { Success = false, Result = (object?)null, Error = error };
                await context.Response.WriteAsJsonAsync(response, cancellationToken: context.RequestAborted);
            }

        }


        private void LogException(Exception exception, HttpContext context, int statusCode)
        {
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

            if (statusCode >= 400 && statusCode < 500)
            {
                logger.LogWarning(exception, "Request rejected at {Method} {Path}. CorrelationId: {CorrelationId}", context.Request.Method, context.Request.Path, context.TraceIdentifier);
            }
            else
            {
                logger.LogError(exception, "Request failed at {Method} {Path}. CorrelationId: {CorrelationId}", context.Request.Method, context.Request.Path, context.TraceIdentifier);
            }

            exception.Data[ExceptionLoggedKey] = true;
        }
    }
}