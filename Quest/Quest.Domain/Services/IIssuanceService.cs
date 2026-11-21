namespace Quest.Domain.Services;

public sealed record IssueScanOutcome(bool Valid, string Message, int? ProductId, string? ProductName, string? PhotoUrl, DateTime? ExpiresAt);

public interface IIssuanceService
{
    /// <summary>Скан QR брони сотрудником выдачи: показывает товар и проверяет действительность.</summary>
    Task<IssueScanOutcome> ScanAsync(int staffUserId, string bookingCode, CancellationToken cancellationToken = default);

    /// <summary>Подтверждение физической выдачи после передачи подарка. Блокирует повтор.</summary>
    Task<IssueConfirmOutcome> ConfirmAsync(int staffUserId, string bookingCode, CancellationToken cancellationToken = default);

    /// <summary>Отмена/ошибочная выдача с причиной (действие требует прав администратора/выдачи).</summary>
    Task ConfirmCancelAsync(int staffUserId, string bookingCode, string reason, CancellationToken cancellationToken = default);
}

public sealed record IssueConfirmOutcome(bool Success, string Message, int? ProductId, string? ProductName);