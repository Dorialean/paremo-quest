namespace Quest.Contracts.Requests;

/// <summary>Параметры запуска мини-приложения ВКонтакте для проверки и создания карты игрока.</summary>
public sealed record RegisterRequest(string LaunchParams);