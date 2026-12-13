namespace ExpenseTracker.Application.Auth;

/// <summary>Minimum password rules, checked before a password is ever hashed.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;

    public static string? Validate(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength)
            return $"Password must be at least {MinLength} characters long.";
        if (!password.Any(char.IsLetter))
            return "Password must contain at least one letter.";
        if (!password.Any(char.IsDigit))
            return "Password must contain at least one digit.";
        return null;
    }
}
