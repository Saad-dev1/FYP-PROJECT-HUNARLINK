using System.Net;
using System.Text.Json;
using FluentValidation;
using HunarLink.Shared.Exceptions;
using HunarLink.Shared.Wrappers;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Api.Middleware;

/// <summary>
/// Catches exceptions from anywhere in the pipeline and turns them into a
/// consistent <see cref="ApiResponse{T}"/> JSON body, so controllers never
/// need their own try/catch blocks for expected failure cases.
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
        var (statusCode, response) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                ApiResponse<object>.FailureResponse(
                    "One or more validation errors occurred.",
                    validationEx.Errors.Select(e => e.ErrorMessage).ToList())),

            // Two requests raced on the same row (status change / wallet balance).
            // The loser's save is rejected; tell the client to refresh and retry.
            DbUpdateConcurrencyException => (
                HttpStatusCode.Conflict,
                ApiResponse<object>.FailureResponse("This was just updated by another action. Refresh and try again.")),

            AppException appEx => (
                appEx.StatusCode,
                ApiResponse<object>.FailureResponse(appEx.Message)),

            _ => (
                HttpStatusCode.InternalServerError,
                ApiResponse<object>.FailureResponse("An unexpected error occurred. Please try again."))
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
