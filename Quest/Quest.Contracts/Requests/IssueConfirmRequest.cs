namespace Quest.Contracts.Requests;

/// <summary>Подтверждение физической выдачи сотрудником.</summary>
public sealed record IssueConfirmRequest(string BookingCode);