namespace OS.Model;

public class Grzybiarz
{
    public const int MAX_EMAIL_LENGTH = 200;
    public const int MAX_NAME_LENGTH = 100;

    private string _email = string.Empty;
    private string _imie = string.Empty;
    private string _nazwisko = string.Empty;

    public int Id { get; set; }
    public string Email
    public string? GoogleSubject { get; set; }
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

    public string? EmailConfirmationTokenHash { get; set; }
    public DateTime? EmailConfirmationTokenExpiresUtc { get; set; }

    public string? PasswordResetTokenHash { get; set; }
    public DateTime? PasswordResetTokenExpiresUtc { get; set; }
}
