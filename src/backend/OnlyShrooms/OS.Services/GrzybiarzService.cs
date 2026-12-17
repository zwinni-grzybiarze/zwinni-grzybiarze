using System.Net;
using System.Security.Claims;
using OS.Interfaces.Events;
using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;
using OS.Model.Events;
using OS.Services.Security;

namespace OS.Services;

internal sealed class GrzybiarzService(
    IGrzybiarzRepository repository,
    IDomainEventPublisher eventPublisher,
    IEmailSender? emailSender = null,
    IAuthEmailLinks? authEmailLinks = null) : IGrzybiarzService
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
                existing.PendingEmail = null;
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
                existing.PendingEmail = null;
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

    public Task<Grzybiarz?> GetByIdAnyStatusAsync(int id, CancellationToken cancellationToken = default)
        => repository.GetByIdAnyStatusAsync(id, cancellationToken);

    public Task<IReadOnlyList<Grzybiarz>> ListAsync(CancellationToken cancellationToken = default)
        => repository.ListAsync(cancellationToken);

    public async Task<Grzybiarz?> UpdateProfileAsync(int userId, string imie, string nazwisko, string? email = null, CancellationToken cancellationToken = default)
    {
        var user = await repository.GetByIdAnyStatusAsync(userId, cancellationToken);
        if (user is null)
            return null;
        var normalizedEmail = user.NormalizeEmailChange(email);
        if (normalizedEmail is not null)
        {
            await EnsureEmailAvailableAsync(userId, normalizedEmail, cancellationToken);
            EnsureEmailChangeConfigured();
        }
        user.UpdateProfile(imie, nazwisko);
        await repository.UpdateAsync(user, cancellationToken);
        return normalizedEmail is null ? user : await RequestEmailChangeAsync(user, normalizedEmail, cancellationToken);
    }

    public async Task<Grzybiarz?> UpdateRoleAsync(int userId, RolaUzytkownika role, UserContext caller, CancellationToken cancellationToken = default)
    {
        if (caller.Rola != RolaUzytkownika.Admin)
            throw new ForbiddenException("Tylko administrator może zarządzać użytkownikami.");
        if (!Enum.IsDefined(role))
            throw new ValidationFailedException("Nieprawidłowa rola użytkownika.");

        var (result, updated) = await repository.UpdateRoleIfNotLastAdminAsync(userId, role, cancellationToken);
        switch (result)
        {
            case UpdateGrzybiarzRoleResult.Updated:
                if (role != RolaUzytkownika.Admin)
                    await eventPublisher.PublishAsync(new GrzybiarzDemotedFromAdminEvent(userId), CancellationToken.None);
                return updated;
            case UpdateGrzybiarzRoleResult.NotFound:
                return null;
            case UpdateGrzybiarzRoleResult.LastAdmin:
                throw new ForbiddenException("System musi mieć co najmniej jednego administratora.");
            default:
                throw new InvalidOperationException($"Unexpected role update result: {result}");
        }
    }

    public async Task<bool> DeleteAsync(int userId, UserContext caller, CancellationToken cancellationToken = default)
    {
        if (caller.Rola != RolaUzytkownika.Admin)
            throw new ForbiddenException("Tylko administrator może zarządzać użytkownikami.");
        if (caller.UserId == userId)
            throw new ForbiddenException("Administrator nie może usunąć własnego konta.");

        var result = await repository.DeleteAsync(userId, cancellationToken);
        switch (result)
        {
            case DeleteGrzybiarzResult.Deleted:
                await eventPublisher.PublishAsync(new GrzybiarzDeletedEvent(userId), CancellationToken.None);
                return true;
            case DeleteGrzybiarzResult.NotFound:
                return false;
            case DeleteGrzybiarzResult.SoleOrganizer:
                throw new ForbiddenException("Nie można usunąć użytkownika będącego jedynym organizatorem grzybobrania.");
            case DeleteGrzybiarzResult.LastAdmin:
                throw new ForbiddenException("System musi mieć co najmniej jednego administratora.");
            default:
                throw new InvalidOperationException($"Unexpected delete result: {result}");
        }
    }

    private void EnsureEmailChangeConfigured()
    {
        if (emailSender is null || authEmailLinks is null)
            throw new InvalidOperationException("Email change confirmation is not configured.");
    }

    private async Task EnsureEmailAvailableAsync(int userId, string email, CancellationToken cancellationToken)
    {
        var currentOwner = await repository.GetByEmailAsync(email, cancellationToken);
        if (currentOwner is not null && currentOwner.Id != userId)
            throw new ValidationFailedException("Podany adres e-mail jest już zajęty.");
        var pendingOwner = await repository.GetByPendingEmailAsync(email, cancellationToken);
        if (pendingOwner is null || pendingOwner.Id == userId)
            return;
        if (pendingOwner.EmailConfirmationTokenExpiresUtc is DateTime expires && expires >= DateTime.UtcNow)
            throw new ValidationFailedException("Podany adres e-mail jest już zajęty.");
        pendingOwner.PendingEmail = null;
        pendingOwner.EmailConfirmationTokenHash = null;
        pendingOwner.EmailConfirmationTokenExpiresUtc = null;
        await repository.UpdateAsync(pendingOwner, cancellationToken);
    }

    private async Task<Grzybiarz> RequestEmailChangeAsync(Grzybiarz user, string pendingEmail, CancellationToken cancellationToken)
    {
        var sender = emailSender ?? throw new InvalidOperationException("Email change confirmation is not configured.");
        var links = authEmailLinks ?? throw new InvalidOperationException("Email change confirmation is not configured.");
        var priorPending = user.PendingEmail;
        var priorToken = user.EmailConfirmationTokenHash;
        var priorExpiry = user.EmailConfirmationTokenExpiresUtc;
        var rawToken = TokenHasher.CreateRawToken();
        user.PendingEmail = pendingEmail;
        user.EmailConfirmationTokenHash = TokenHasher.Hash(rawToken);
        user.EmailConfirmationTokenExpiresUtc = DateTime.UtcNow.AddHours(24);
        await repository.UpdateAsync(user, cancellationToken);
        var url = links.ConfirmEmailApiUrl(rawToken);
        try
        {
            await sender.SendAsync(
                pendingEmail,
                "Potwierdź nowy adres e-mail OnlyShrooms",
                $"Cześć {user.Imie},\n\nPotwierdź zmianę adresu e-mail klikając w link:\n{url}\n\nLink jest ważny 24 godziny. Do czasu potwierdzenia możesz logować się dotychczasowym adresem.",
                $"<p>Cześć {WebUtility.HtmlEncode(user.Imie)},</p><p>Potwierdź zmianę adresu e-mail:</p><p><a href=\"{WebUtility.HtmlEncode(url)}\">{WebUtility.HtmlEncode(url)}</a></p><p>Link jest ważny 24 godziny. Do czasu potwierdzenia możesz logować się dotychczasowym adresem.</p>",
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            user.PendingEmail = priorPending;
            user.EmailConfirmationTokenHash = priorToken;
            user.EmailConfirmationTokenExpiresUtc = priorExpiry;
            await repository.UpdateAsync(user, CancellationToken.None);
            throw;
        }
        catch
        {
            user.PendingEmail = priorPending;
            user.EmailConfirmationTokenHash = priorToken;
            user.EmailConfirmationTokenExpiresUtc = priorExpiry;
            await repository.UpdateAsync(user, CancellationToken.None);
            throw new ValidationFailedException("Nie udało się wysłać wiadomości potwierdzającej. Spróbuj ponownie.");
        }
        return user;
    }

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
