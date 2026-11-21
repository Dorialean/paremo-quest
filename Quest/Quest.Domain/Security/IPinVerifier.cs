namespace Quest.Domain.Security;

/// <summary>Проверка PIN-кода против сохранённого хэша (формат PasswordHasher<T>).</summary>
public interface IPinVerifier
{
    /// <summary>Возвращает true, если PIN совпадает с сохранённым хэшем.</summary>
    bool Verify(string pin, string storedPinHash);
}