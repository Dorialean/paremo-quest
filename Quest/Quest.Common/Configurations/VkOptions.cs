namespace Quest.Common.Configurations;

/// <summary>Настройки приложения ВКонтакте (секрет хранится в конфигурации/секретах, не в коде).</summary>
public sealed class VkOptions
{
    public const string SectionName = "Vk";

    public int AppId { get; set; }

    public string Secret { get; set; } = string.Empty;

    /// <summary>В development-режиме строгая проверка подписи пропускается.</summary>
    public bool IsDevelopment { get; set; } = true;

    /// <summary>Если true, подпись параметров запуска не проверяется.
    /// Это ДОПУСТИМО ТОЛЬКО в Development-окружении; в Production флаг должен быть false.</summary>
    public bool AllowUnsignedLaunchParams { get; set; }
}