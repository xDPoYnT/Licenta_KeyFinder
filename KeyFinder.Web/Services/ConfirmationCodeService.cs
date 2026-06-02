using System.Collections.Concurrent;

namespace KeyFinder.Web.Services;

/// <summary>
/// Holds pending registration confirmations in memory.
/// Codes expire after 15 minutes.
/// </summary>
public class ConfirmationCodeService
{
    private record PendingRegistration(
        string DisplayName,
        string Email,
        string Password,       // plain-text, stored in memory only for 15 min
        string Code,
        DateTime ExpiresAt
    );

    private readonly ConcurrentDictionary<string, PendingRegistration> _pending = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates a 6-digit code and stores the pending registration. Returns the code.</summary>
    public string CreateCode(string email, string displayName, string password)
    {
        // Purge expired entries
        var now = DateTime.UtcNow;
        foreach (var kv in _pending)
            if (kv.Value.ExpiresAt < now)
                _pending.TryRemove(kv.Key, out _);

        var code = Random.Shared.Next(100_000, 999_999).ToString();
        _pending[email] = new PendingRegistration(displayName, email, password, code, now.AddMinutes(15));
        return code;
    }

    /// <summary>
    /// Validates the code. Returns (success, displayName, password).
    /// On success removes the entry.
    /// </summary>
    public (bool Ok, string? DisplayName, string? Password, string? Error) ValidateCode(string email, string code)
    {
        if (!_pending.TryGetValue(email, out var reg))
            return (false, null, null, "Nicio cerere de confirmare pentru acest email.");

        if (DateTime.UtcNow > reg.ExpiresAt)
        {
            _pending.TryRemove(email, out _);
            return (false, null, null, "Codul a expirat. Înregistrează-te din nou.");
        }

        if (reg.Code != code.Trim())
            return (false, null, null, "Cod incorect. Verifică emailul și încearcă din nou.");

        _pending.TryRemove(email, out _);
        return (true, reg.DisplayName, reg.Password, null);
    }

    public bool HasPending(string email) =>
        _pending.TryGetValue(email, out var r) && r.ExpiresAt > DateTime.UtcNow;
}
