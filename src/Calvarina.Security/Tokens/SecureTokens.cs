using System.Security.Cryptography;
using System.Text;

namespace Calvarina.Security.Tokens;

/// <summary>Gettoni casuali non indovinabili e loro impronta SHA-256 (da salvare al posto del gettone).</summary>
public static class SecureTokens
{
    public static string Create(int bytes = 32) =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(bytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Fingerprint(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
