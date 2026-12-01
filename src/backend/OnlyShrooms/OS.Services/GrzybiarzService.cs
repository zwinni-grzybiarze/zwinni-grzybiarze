using System.Security.Claims;
using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;

namespace OS.Services;

internal sealed class GrzybiarzService(IGrzybiarzRepository repository) : IGrzybiarzService
{
    public const string EmailVerifiedClaimType = "email_verified";

    public Task<IReadOnlyList<Grzybiarz>> GetAllAsync(
        CancellationToken cancellationToken = default)
        => repository.GetAllAsync(cancellationToken);

    public async Task<Grzybiarz> AddAsync(ClaimsPrincipal userIdentity, CancellationToken cancellationToken = default)
    {
        var email = userIdentity.FindFirst(ClaimTypes.Email)?.Value?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email))
            throw new ValidationFailedException("Email is required.");

        var subject = userIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(subject))
            throw new ValidationFailedException("Google subject is required.");

        var emailVerified = userIdentity.FindFirst(EmailVerifiedClaimType)?.Value;
        if (!string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase))
            throw new ValidationFailedException("Email address is not verified.");

        var imie = TruncateName(userIdentity.FindFirst(ClaimTypes.GivenName)?.Value?.Trim(), Grzybiarz.MAX_NAME_LENGTH);
        var nazwisko = TruncateName(userIdentity.FindFirst(ClaimTypes.Surname)?.Value?.Trim(), Grzybiarz.MAX_NAME_LENGTH);
        if (string.IsNullOrWhiteSpace(imie))
            imie = "Google";
        if (string.IsNullOrWhiteSpace(nazwisko))
            nazwisko = "User";

        var bySubject = await repository.GetByGoogleSubjectAsync(subject, cancellationToken);
        if (bySubject is not null)
            return await UpdateIfChangedAsync(bySubject, email, imie, nazwisko, cancellationToken);

        var existing = await repository.GetByEmailAsync(email, cancellationToken);
        if (existing is not null)
        {
            if (!string.IsNullOrWhiteSpace(existing.GoogleSubject))
                throw new ValidationFailedException("Email is already linked to a different Google account.");

            existing.GoogleSubject = subject;

            if (!existing.EmailConfirmed)
            {
                // Unconfirmed registration may be a squat: Google verified mailbox ownership,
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
            if (existing.EmailConfirmationTokenHash is not null || existing.EmailConfirmationTokenExpiresUtc is not null)
            {
                existing.EmailConfirmationTokenHash = null;
                existing.EmailConfirmationTokenExpiresUtc = null;
            }
            if (string.IsNullOrWhiteSpace(existing.Imie) || (existing.Imie == "Google" && imie != "Google"))
                existing.Imie = imie;
            if (string.IsNullOrWhiteSpace(existing.Nazwisko) || (existing.Nazwisko == "User" && nazwisko != "User"))
                existing.Nazwisko = nazwisko;

            return await repository.UpdateAsync(existing, cancellationToken);
        }

        return await repository.AddAsync(
            new Grzybiarz
            {
                GoogleSubject = subject,
                Email = email,
                Imie = imie,
                Nazwisko = nazwisko,
                EmailConfirmed = true,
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
        CancellationToken cancellationToken)
    {
        var changed = false;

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

        return changed
            ? await repository.UpdateAsync(existing, cancellationToken)
            : existing;
    }
}
