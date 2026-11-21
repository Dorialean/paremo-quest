namespace Quest.Dal.Contexts.Quest.Entities;

public enum BotConversationState
{
    None = 0,
    WaitingForPin = 1,
    WaitingForRole = 2,
    WaitingForBookingCode = 10,
    WaitingForIssueConfirmation = 11,
    WaitingForCancellationReason = 12,
    // Остатки/квоты
    WaitingForStockQuota = 20,
    WaitingForStockReason = 21,
    WaitingForStockDate = 23,
    // Админ-действия
    WaitingForEmployeeZone = 30,
    WaitingForAdminText = 31,
    WaitingForActivityId = 32,
    WaitingForActivityPoints = 33,
    // Выдачи/реверс
    WaitingForIssuanceReversalReason = 40,
    WaitingForIssuanceReversalId = 43,
    // Игроки
    WaitingForBalanceCorrection = 41,
    WaitingForCorrectionReason = 42,
    WaitingForPlayerVkId = 50
}

public sealed class BotConversation
{
    public long VkUserId { get; set; }
    public BotConversationState State { get; set; }
    public string? ContextJson { get; set; }
    public int FailedPinAttempts { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime UpdatedAt { get; set; }
}