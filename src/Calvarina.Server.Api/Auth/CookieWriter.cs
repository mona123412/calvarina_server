using Microsoft.AspNetCore.Http;

namespace Calvarina.Server.Api.Auth;

/// <summary>Cookie sempre HttpOnly (non leggibili da JavaScript) e SameSite=Strict.</summary>
public static class CookieWriter
{
    public static void Set(HttpResponse response, string name, string value, TimeSpan? lifetime = null)
    {
        response.Cookies.Append(name, value, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            IsEssential = true,
            Path = "/",
            Expires = lifetime.HasValue ? DateTimeOffset.UtcNow.Add(lifetime.Value) : null
        });
    }

    public static void Delete(HttpResponse response, string name) =>
        response.Cookies.Delete(name, new CookieOptions { Path = "/", SameSite = SameSiteMode.Strict });
}
