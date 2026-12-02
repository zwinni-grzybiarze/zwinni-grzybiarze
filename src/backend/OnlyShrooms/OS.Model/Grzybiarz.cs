namespace OS.Model;

public class Grzybiarz
{
    public const int MAX_EMAIL_LENGTH = 200;
    public const int MAX_NAME_LENGTH = 100;

    private string _email = string.Empty;
    private string _imie = string.Empty;
    private string _nazwisko = string.Empty;

    public int Id { get; set; }
    public string? GoogleSubject { get; set; }
    public string Email
    {
        get => _email;
        set
        {
            if (value.Length > MAX_EMAIL_LENGTH)
                throw new ValidationFailedException($"E-mail może mieć maksymalnie {MAX_EMAIL_LENGTH} znaków.");

            _email = value;
        }
    }

    public string Imie
    {
        get => _imie;
        set
        {
            if (value.Length > MAX_NAME_LENGTH)
                throw new ValidationFailedException($"Imię może mieć maksymalnie {MAX_NAME_LENGTH} znaków.");

            _imie = value;
        }
    }

    public string Nazwisko
    {
        get => _nazwisko;
        set
        {
            if (value.Length > MAX_NAME_LENGTH)
                throw new ValidationFailedException($"Nazwisko może mieć maksymalnie {MAX_NAME_LENGTH} znaków.");

            _nazwisko = value;
        }
    }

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
        if (GoogleSubject is not null)
            throw new ValidationFailedException("Adresu e-mail konta Google nie można zmienić.");
        if (normalized.Length > MAX_EMAIL_LENGTH
            || !System.Net.Mail.MailAddress.TryCreate(normalized, out var address)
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
