namespace Quest.Contracts.Requests;

/// <summary>Сканирование QR сотрудника: посетитель сам считывает токен задания.</summary>
public sealed record ScanQrRequest(string QrToken);