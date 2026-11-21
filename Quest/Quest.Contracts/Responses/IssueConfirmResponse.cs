namespace Quest.Contracts.Responses;

public sealed record IssueConfirmResponse(
    bool Success,
    string Message,
    int? ProductId,
    string? ProductName);