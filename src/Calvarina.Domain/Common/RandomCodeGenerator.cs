using System.Security.Cryptography;

namespace Calvarina.Domain.Common;

/// <summary>Genera codici numerici casuali e tutti diversi tra loro (bandiere/bomba senza NFC).</summary>
public static class RandomCodeGenerator
{
    public static List<string> Generate(int count, int digits)
    {
        digits = Math.Clamp(digits, 3, 6);
        int max = (int)Math.Pow(10, digits);
        int min = max / 10; // niente zeri iniziali: più facile da ricordare
        var result = new HashSet<string>();
        while (result.Count < count)
            result.Add(RandomNumberGenerator.GetInt32(min, max).ToString());
        return result.ToList();
    }

    public static string GenerateOne(int digits) => Generate(1, digits)[0];
}
