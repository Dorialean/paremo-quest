namespace Quest.Domain.Services;

public sealed record IssueScanOutcome(bool Valid, string Message, int? ProductId, string? ProductName, string? PhotoUrl, DateTime? ExpiresAt, string? BookingCode = null);

public interface IIssuanceService
{
    /// <summary>Скан QR брони сотрудником выдачи: показывает товар и проверяет действительность.</summary>
    Task<IssueScanOutcome> ScanAsync(int staffUserId, string bookingCode, CancellationToken cancellationToken = default);

    /// <summary>Подтверждение физической выдачи после передачи подарка. Идемпотентно — повторный вызов возвращает определённый результат.</summary>
    Task<IssueConfirmOutcome> ConfirmAsync(int staffUserId, string bookingCode, CancellationToken cancellationToken = default);

    /// <summary>Отмена/ошибочная выдача (только роль выдачи/администратор).</summary>
    Task CancelActiveReservationAsync(int staffUserId, string bookingCode, string reason, CancellationToken cancellationToken = default);

    /// <summary>Реверс уже выданного приза (только администратор).</summary>
    Task ReverseIssuanceAsync(int administratorUserId, int issuanceId, string reason, CancellationToken cancellationToken = default);
}

public sealed record IssueConfirmOutcome(bool Success, string Message, int? ProductId, string? ProductName);