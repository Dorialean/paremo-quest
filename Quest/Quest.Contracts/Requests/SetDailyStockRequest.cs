namespace Quest.Contracts.Requests;

/// <summary>Установка/корректировка дневной квоты товара администратором.</summary>
public sealed record SetDailyStockRequest(DateOnly Date, int Quota);