namespace Quest.Domain.Dtos;

/// <summary>Сотрудник в списке администрирования персонала.</summary>
public sealed record StaffMemberDto(
    int UserId,
    long VkUserId,
    IReadOnlyList<string> RoleNames,
    string Status,
    int? ZoneId,
    DateTime? LastSeenAt);

/// <summary>Активность в представлении администрирования.</summary>
public sealed record ActivityAdminDto(
    int Id,
    string Name,
    int Points,
    string TypeCode,
    bool Enabled,
    int ZoneId,
    string ZoneName);

/// <summary>Просмотр QR-кода (непрозрачный токен возвращается только при создании/перевыпуске).</summary>
public sealed record QrCodeViewDto(
    int QrCodeId,
    int ActivityId,
    string ActivityName,
    string Token);

/// <summary>Дневной остаток товара для администрирования.</summary>
public sealed record DailyStockViewDto(
    int ProductId,
    string ProductName,
    DateOnly Date,
    int Quota,
    int Reserved,
    int Issued,
    int Available);

/// <summary>Бронь в представлении администрирования/истории.</summary>
public sealed record ReservationViewDto(
    int ReservationId,
    string BookingCode,
    long VkUserId,
    int ProductId,
    string ProductName,
    DateOnly MoscowDate,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    string ReservationStatus,
    int PaymentPoints);

/// <summary>Выдача в представлении администрирования/истории.</summary>
public sealed record IssuanceViewDto(
    int IssuanceId,
    int ReservationId,
    long VkUserId,
    int ProductId,
    string ProductName,
    DateTime IssuedAt,
    string Status,
    DateTime? ReversedAt);

/// <summary>Игрок в представлении администрирования.</summary>
public sealed record PlayerAdminDto(
    int UserId,
    long VkUserId,
    DateTime RegisteredAt,
    int Balance,
    bool PrizeIssued,
    IReadOnlyList<string> RoleNames,
    string? Status);

/// <summary>Корректировка баланса игрока.</summary>
public sealed record BalanceAdjustmentDto(
    int Id,
    int UserId,
    long VkUserId,
    int Delta,
    int BalanceBefore,
    int BalanceAfter,
    string Reason,
    int AdjustedByUserId,
    DateTime CreatedAt);

/// <summary>Строка суточной сводки для админ-меню.</summary>
public sealed record ReportSummaryRow(
    DateOnly Date,
    int Registrations,
    int Accruals,
    int Issuances,
    int Reservations);