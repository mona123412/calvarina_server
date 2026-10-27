using Calvarina.Data.Stores;
using Calvarina.Security.Passwords;
using Calvarina.Security.Sessions;
using Calvarina.Server.Api.Http;
using Microsoft.AspNetCore.Http;

namespace Calvarina.Server.Api.Auth;

/// <summary>
/// Password admin e "bolla" dashboard/impostazioni. La password è salvata solo come hash Argon2id.
/// Finché si resta dentro la bolla vale la sessione (cookie); uscendo verso la lobby la sessione
/// viene chiusa e per rientrare serve di nuovo la password.
/// </summary>
public sealed class AdminAuthService
{
    private readonly CredentialStore _store;
    private readonly IPasswordHasher _hasher;
    private readonly AdminSessionStore _sessions;
    private readonly LoginThrottle _throttle;
    private string? _passwordHash;
    private bool _requirePassword = true;

    public AdminAuthService(CredentialStore store, IPasswordHasher hasher, AdminSessionStore sessions, LoginThrottle throttle)
    {
        _store = store;
        _hasher = hasher;
        _sessions = sessions;
        _throttle = throttle;
    }

    public bool HasPassword => _passwordHash != null;
    public bool RequirePassword => _requirePassword;
    /// <summary>La password viene effettivamente chiesta.</summary>
    public bool IsProtected => HasPassword && _requirePassword;

    public async Task LoadAsync()
    {
        var credential = await _store.GetAsync();
        _passwordHash = credential.PasswordHash;
        _requirePassword = credential.RequirePassword;
    }

    public bool IsAuthorized(HttpContext context) =>
        !IsProtected || _sessions.Validate(context.Request.Cookies[CookieNames.AdminSession]);

    public LoginOutcome Login(HttpContext context, string? password)
    {
        if (!IsProtected)
        {
            StartSession(context);
            return LoginOutcome.Success;
        }

        var client = ClientAddress.Of(context);
        if (_throttle.RetryAfter(client) is { } wait)
            return LoginOutcome.Throttled(wait);

        if (string.IsNullOrEmpty(password) || !_hasher.Verify(password, _passwordHash!))
        {
            _throttle.RegisterFailure(client);
            return LoginOutcome.Wrong;
        }

        _throttle.RegisterSuccess(client);
        StartSession(context);
        return LoginOutcome.Success;
    }

    public void Logout(HttpContext context)
    {
        _sessions.Revoke(context.Request.Cookies[CookieNames.AdminSession]);
        CookieWriter.Delete(context.Response, CookieNames.AdminSession);
    }

    /// <summary>Verifica la password attuale (per cambiarla/eliminarla). Sempre vera se non esiste.</summary>
    public bool CheckCurrent(HttpContext context, string? current, out string error)
    {
        error = "";
        if (!HasPassword) return true;
        var client = ClientAddress.Of(context);
        if (_throttle.RetryAfter(client) is { } wait)
        {
            error = $"Troppi tentativi: riprova tra {Math.Ceiling(wait.TotalSeconds)} secondi.";
            return false;
        }
        if (!string.IsNullOrEmpty(current) && _hasher.Verify(current, _passwordHash!))
        {
            _throttle.RegisterSuccess(client);
            return true;
        }
        _throttle.RegisterFailure(client);
        error = "Password attuale errata.";
        return false;
    }

    public async Task ChangePasswordAsync(HttpContext context, string newPassword)
    {
        _passwordHash = _hasher.Hash(newPassword);
        _requirePassword = true;
        await _store.SaveAsync(_passwordHash, _requirePassword);
        _sessions.RevokeAll();
        StartSession(context);
    }

    public async Task DeletePasswordAsync()
    {
        _passwordHash = null;
        _requirePassword = true;
        await _store.SaveAsync(null, true);
        _sessions.RevokeAll();
    }

    public async Task SetRequirePasswordAsync(bool require)
    {
        _requirePassword = require;
        await _store.SaveAsync(_passwordHash, require);
    }

    private void StartSession(HttpContext context)
    {
        _sessions.Revoke(context.Request.Cookies[CookieNames.AdminSession]);
        CookieWriter.Set(context.Response, CookieNames.AdminSession, _sessions.Create());
    }
}
