namespace Quest.Domain.Dtos;

public sealed record AccrualDto(
    int Id,
    int UserId,
    int ActivityId,
    int QrCodeId,
    int Points,
    DateTime CreatedAt,
    string OperationKey);