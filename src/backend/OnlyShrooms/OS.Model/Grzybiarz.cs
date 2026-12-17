using System.Net.Mail;

namespace OS.Model;

public class Grzybiarz
{
    public const int MAX_EMAIL_LENGTH = 200;
    public const int MAX_NAME_LENGTH = 100;

    public int Id { get; set; }
    public string? GoogleSubject { get; set; }
    public bool IsGoogleAccount => GoogleSubject is not null;

    public string Email
    {
        get;
        set
        {
            if (value.Length > MAX_EMAIL_LENGTH)
                throw new ValidationFailedException($"E-mail może mieć maksymalnie {MAX_EMAIL_LENGTH} znaków.");

            field = value;
        }
    } = string.Empty;

    public string Imie
    {
        get;
        set
        {
            if (value.Length > MAX_NAME_LENGTH)
                throw new ValidationFailedException($"Imię może mieć maksymalnie {MAX_NAME_LENGTH} znaków.");

            field = value;
        }
    } = string.Empty;

    public string Nazwisko
    {
        get;
        set
        {
            if (value.Length > MAX_NAME_LENGTH)
                throw new ValidationFailedException($"Nazwisko może mieć maksymalnie {MAX_NAME_LENGTH} znaków.");

            field = value;
        }
    } = string.Empty;

    public string? PasswordHash { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? PendingEmail { get; set; }
    public RolaUzytkownika Rola { get; set; } = RolaUzytkownika.Uzytkownik;

    public string? EmailConfirmationTokenHash { get; set; }
    public DateTime? EmailConfirmationTokenExpiresUtc { get; set; }

    public string? PasswordResetTokenHash { get; set; }
    public DateTime? PasswordResetTokenExpiresUtc { get; set; }

    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    public string? NormalizeEmailChange(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var normalized = NormalizeEmail(email);
        if (normalized == Email)
            return null;
        if (IsGoogleAccount)
            throw new ValidationFailedException("Adresu e-mail konta Google nie można zmienić.");
        if (normalized.Length > MAX_EMAIL_LENGTH
            || !MailAddress.TryCreate(normalized, out var address)
            || !string.Equals(address.Address, normalized, StringComparison.OrdinalIgnoreCase))
            throw new ValidationFailedException("Podaj poprawny adres e-mail.");
        return normalized;
    }

    public void UpdateProfile(string imie, string nazwisko)
    {
        Imie = imie?.Trim() ?? string.Empty;
        Nazwisko = nazwisko?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(Imie))
            throw new ValidationFailedException("Imię jest wymagane.");
        if (string.IsNullOrWhiteSpace(Nazwisko))
            throw new ValidationFailedException("Nazwisko jest wymagane.");
    }

    public void UpdateRole(RolaUzytkownika role)
    {
        if (!Enum.IsDefined(role))
            throw new ValidationFailedException("Nieprawidłowa rola użytkownika.");
        Rola = role;
    }
}
