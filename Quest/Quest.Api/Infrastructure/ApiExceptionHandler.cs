using System.Net;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Quest.Domain.Exceptions;

namespace Quest.Api.Infrastructure;

public static class ApiExceptionHandler
{
    /// <summary>Коды бизнес-конфликтов, возвращаемые как 409 Conflict.</summary>
    private static readonly HashSet<string> ConflictCodes =
    [
        "qr_unavailable",
        "activity_already_completed",
        "claw_attempt_already_recorded",
        "purchase_limit_reached",
        "insufficient_points",
        "insufficient_level",
        "product_out_of_stock",
        "active_reservation_exists",
        "reservation_expired",
        "reservation_already_processed",
        "prize_already_issued",
        "forbidden"
    ];

    public static async Task HandleAsync(HttpContext context)
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var traceId = context.TraceIdentifier;

        var (statusCode, title, code) = Map(exception);

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsJsonAsync(new
        {
            title,
            status = (int)statusCode,
            code,
            traceId
        });
    }

    private static (HttpStatusCode Status, string Title, string Code) Map(Exception? exception)
    {
        switch (exception)
        {
            case VkAuthException:
                return (HttpStatusCode.Unauthorized, exception.Message, "invalid_vk_signature");

            case NotFoundException:
                return (HttpStatusCode.NotFound, exception.Message, "user_not_found");

            case ValidationException validation:
                return (HttpStatusCode.BadRequest, validation.Message, "validation_error");

            case DomainException domain:
            {
                if (domain.Code == "user_not_found")
                {
                    return (HttpStatusCode.NotFound, domain.Message, "user_not_found");
                }

                if (domain.Code == "invalid_vk_signature")
                {
                    return (HttpStatusCode.Unauthorized, domain.Message, "invalid_vk_signature");
                }

                if (domain.Code == "invalid_profile")
                {
                    return (HttpStatusCode.BadRequest, domain.Message, "invalid_profile");
                }

                if (ConflictCodes.Contains(domain.Code))
                {
                    return (HttpStatusCode.Conflict, domain.Message, domain.Code);
                }

                return (HttpStatusCode.Conflict, domain.Message, domain.Code);
            }
            default:
                return (HttpStatusCode.InternalServerError, "Внутренняя ошибка сервера.", "internal_error");
        }
    }
}