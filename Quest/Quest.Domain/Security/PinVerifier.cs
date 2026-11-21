using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace Quest.Domain.Security;

/// <summary>
/// Проверка PIN-кода против сохранённого хэша.
/// Поддерживает формат <c>Microsoft.AspNetCore.Identity.PasswordHasher<TUser></c> (PBKDF2-HMACSHA1 с совместимой разметкой), 
/// т.е. хэш, полученный через <c>new PasswordHasher<object>().HashPassword(...)</c>.
/// PIN не сохраняется в открытом виде.
/// </summary>
public sealed class PinVerifier : IPinVerifier
{
    private readonly PasswordHasher<object> _hasher = new();

    public bool Verify(string pin, string storedPinHash)
    {
        if (string.IsNullOrEmpty(pin) || string.IsNullOrEmpty(storedPinHash))
        {
            return false;
        }

        var result = _hasher.VerifyHashedPassword(null, storedPinHash, pin);
        return result == PasswordVerificationResult.Success;
    }
}