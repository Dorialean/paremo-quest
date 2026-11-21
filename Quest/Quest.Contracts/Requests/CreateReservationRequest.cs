namespace Quest.Contracts.Requests;

/// <summary>Создание брони подарка на сегодняшний день.</summary>
public sealed record CreateReservationRequest(int ProductId);