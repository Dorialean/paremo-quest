namespace Quest.Contracts.Requests;

/// <summary>Сканирование QR брони сотрудником выдачи.</summary>
public sealed record IssueScanRequest(string BookingCode);