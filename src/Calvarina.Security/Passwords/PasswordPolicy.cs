namespace Calvarina.Security.Passwords;

public static class PasswordPolicy
{
    public const int MinLength = 6;
    public const int MaxLength = 128;

    public static string? Validate(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength)
            return $"La password deve avere almeno {MinLength} caratteri.";
        if (password.Length > MaxLength)
            return "Password troppo lunga.";
        return null;
    }
}
