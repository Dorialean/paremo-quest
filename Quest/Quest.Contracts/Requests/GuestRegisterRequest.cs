namespace Quest.Contracts.Requests;

/// <summary>Вход браузерного игрока по ссылке/нику профиля ВКонтакте.
/// Используется вне клиента ВК, где подписанные launch params недоступны.</summary>
public sealed record GuestRegisterRequest(string Profile);
