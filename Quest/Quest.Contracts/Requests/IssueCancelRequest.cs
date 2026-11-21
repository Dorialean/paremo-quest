namespace Quest.Contracts.Requests;

/// <summary>Отмена/ошибочная выдача сотрудником с указанием причины.</summary>
public sealed record IssueCancelRequest(string BookingCode, string Reason);