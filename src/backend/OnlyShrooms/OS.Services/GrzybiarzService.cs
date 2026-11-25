using System.Security.Claims;
using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;

namespace OS.Services;

internal sealed class GrzybiarzService(IGrzybiarzRepository repository) : IGrzybiarzService
{
    public const string EmailVerifiedClaimType = "email_verified";

    public async Task<Grzybiarz> AddAsync(ClaimsPrincipal userIdentity, CancellationToken cancellationToken = default)
    {
        var email = userIdentity.FindFirst(ClaimTypes.Email)?.Value?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Valid email is required", nameof(userIdentity));
        var subject = userIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ValidationFailedException("Google subject is required.");
        }

        var emailVerified = userIdentity.FindFirst("email_verified")?.Value;
        if (!string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase))
        var email = userIdentity.FindFirst(ClaimTypes.Email)?.Value;
        if (string.IsNullOrWhiteSpace(email))
            throw new UnauthorizedAccessException("Adres e-mail konta Google nie jest zweryfikowany.");

        var imie = TruncateName(userIdentity.FindFirst(ClaimTypes.GivenName)?.Value?.Trim(), Grzybiarz.MAX_NAME_LENGTH);
        var nazwisko = TruncateName(userIdentity.FindFirst(ClaimTypes.Surname)?.Value?.Trim(), Grzybiarz.MAX_NAME_LENGTH);
        if (string.IsNullOrWhiteSpace(imie))
            imie = "Google";
        if (string.IsNullOrWhiteSpace(nazwisko))
            nazwisko = "User";

        var existing = await repository.GetByEmailAsync(email, cancellationToken);
        if (existing is not null)
        {
            if (!existing.EmailConfirmed)
            throw new ValidationFailedException("Email is required.");
        }

        var emailVerified = userIdentity.FindFirst(EmailVerifiedClaimType)?.Value;
        if (!string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase))
            {
                // Unconfirmed registration may be a squat: Google verified mailbox ownership,
            throw new ValidationFailedException("Email address is not verified.");
                // so drop the unconfirmed password and claim the profile.
                existing.EmailConfirmed = true;
                existing.EmailConfirmationTokenHash = null;
                existing.EmailConfirmationTokenExpiresUtc = null;
                existing.PasswordHash = null;
                existing.PasswordResetTokenHash = null;
                existing.PasswordResetTokenExpiresUtc = null;
                existing.Imie = imie;
                existing.Nazwisko = nazwisko;
                return await repository.UpdateAsync(existing, cancellationToken);
            }

            // Already-confirmed owner: preserve their password and custom profile name;
            // only clean up any leftover confirmation token or fill missing default names.
            var dirty = false;
            if (existing.EmailConfirmationTokenHash is not null || existing.EmailConfirmationTokenExpiresUtc is not null)
            {
                existing.EmailConfirmationTokenHash = null;
                existing.EmailConfirmationTokenExpiresUtc = null;
                dirty = true;
            }
            if (string.IsNullOrWhiteSpace(existing.Imie) || (existing.Imie == "Google" && imie != "Google"))
            {
                existing.Imie = imie;
                dirty = true;
            }
            if (string.IsNullOrWhiteSpace(existing.Nazwisko) || (existing.Nazwisko == "User" && nazwisko != "User"))
            {
                existing.Nazwisko = nazwisko;
                dirty = true;
            }

            return dirty
                ? await repository.UpdateAsync(existing, cancellationToken)
                : existing;
        }

        var grzybiarz = new Grzybiarz
        {
            Email = email,
            Imie = imie,
            Nazwisko = nazwisko,
            EmailConfirmed = true,
        };


        var imie = userIdentity.FindFirst(ClaimTypes.GivenName)?.Value ?? string.Empty;
        var nazwisko = userIdentity.FindFirst(ClaimTypes.Surname)?.Value ?? string.Empty;

        var bySubject = await repository.GetByGoogleSubjectAsync(subject, cancellationToken);
        if (bySubject is not null)
        {
            return await UpdateIfChangedAsync(bySubject, email, imie, nazwisko, cancellationToken);
        }

        var byEmail = await repository.GetByEmailAsync(email, cancellationToken);
        if (byEmail is not null)
        {
            if (!string.IsNullOrWhiteSpace(byEmail.GoogleSubject))
            {
                throw new ValidationFailedException("Email is already linked to a different Google account.");
            }

            byEmail.GoogleSubject = subject;
            return await UpdateIfChangedAsync(byEmail, email, imie, nazwisko, cancellationToken, force: true);
        }

        return await repository.AddAsync(
            new Grzybiarz
            {
                GoogleSubject = subject,
                Email = email,
                Imie = imie,
                Nazwisko = nazwisko,
            },
            cancellationToken);
    }

    private static string? TruncateName(string? value, int maxLength) =>
        string.IsNullOrEmpty(value) || value.Length <= maxLength
            ? value
            : value[..maxLength];

    public Task<Grzybiarz?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => repository.GetByEmailAsync(email.Trim().ToLowerInvariant(), cancellationToken);

    public Task<Grzybiarz?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => repository.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Grzybiarz>> ListAsync(CancellationToken cancellationToken = default)
        => repository.ListAsync(cancellationToken);

    private async Task<Grzybiarz> UpdateIfChangedAsync(
        Grzybiarz existing,
        string email,
        string imie,
        string nazwisko,
        CancellationToken cancellationToken,
        bool force = false)
    {
        var changed = force;

        if (!string.Equals(existing.Email, email, StringComparison.Ordinal))
        {
            existing.Email = email;
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(imie) && existing.Imie != imie)
        {
            existing.Imie = imie;
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(nazwisko) && existing.Nazwisko != nazwisko)
        {
            existing.Nazwisko = nazwisko;
            changed = true;
        }

        if (!changed)
        {
            return existing;
        }

        return await repository.UpdateAsync(existing, cancellationToken) ?? existing;
    }
}
