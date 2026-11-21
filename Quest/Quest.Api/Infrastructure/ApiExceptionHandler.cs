using System.Net;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Quest.Domain.Exceptions;

namespace Quest.Api.Infrastructure;

public static class ApiExceptionHandler
{
    public static async Task HandleAsync(HttpContext context)
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        var (statusCode, message) = exception switch
        {
            NotFoundException => (HttpStatusCode.NotFound, exception.Message),
            BusinessRuleException => (HttpStatusCode.BadRequest, exception.Message),
            VkAuthException => (HttpStatusCode.Unauthorized, exception.Message),
            ValidationException validation => (HttpStatusCode.BadRequest, validation.Message),
            _ => (HttpStatusCode.InternalServerError, "Внутренняя ошибка сервера.")
        };

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = message });
    }
}