using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace Calvarina.Security.Passwords;

/// <summary>
/// Hash delle password con Argon2id (vincitore della Password Hashing Competition e prima scelta
/// raccomandata da OWASP). Parametri: 19 MiB di memoria, 2 iterazioni, 1 thread (minimo OWASP,
/// sostenibile anche su Raspberry Pi). Sale casuale di 16 byte per ogni password.
///
/// Formato salvato: argon2id$v=19$m=19456,t=2,p=1$&lt;sale base64&gt;$&lt;hash base64&gt;
/// I parametri sono salvati con l'hash, così si possono alzare in futuro senza invalidare le vecchie password.
/// </summary>
public sealed class Argon2PasswordHasher : IPasswordHasher
{
    private const int MemoryKiB = 19456;
    private const int Iterations = 2;
    private const int Parallelism = 1;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = Compute(password, salt, MemoryKiB, Iterations, Parallelism, HashBytes);
        return $"argon2id$v=19$m={MemoryKiB},t={Iterations},p={Parallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string encodedHash)
    {
        try
        {
            var parts = encodedHash.Split('$');
            if (parts.Length != 5 || parts[0] != "argon2id") return false;

            int m = 0, t = 0, p = 0;
            foreach (var kv in parts[2].Split(','))
            {
                var pair = kv.Split('=');
                int value = int.Parse(pair[1]);
                switch (pair[0])
                {
                    case "m": m = value; break;
                    case "t": t = value; break;
                    case "p": p = value; break;
                }
            }

            var salt = Convert.FromBase64String(parts[3]);
            var expected = Convert.FromBase64String(parts[4]);
            var actual = Compute(password, salt, m, t, p, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] Compute(string password, byte[] salt, int memoryKiB, int iterations, int parallelism, int length)
    {
        using var argon = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = memoryKiB,
            Iterations = iterations,
            DegreeOfParallelism = parallelism
        };
        return argon.GetBytes(length);
    }
}
