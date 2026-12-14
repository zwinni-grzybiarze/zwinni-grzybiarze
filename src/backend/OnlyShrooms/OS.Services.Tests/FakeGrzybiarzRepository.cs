using OS.Interfaces.Repositories;
using OS.Model;

namespace OS.Services.Tests;

internal sealed class FakeGrzybiarzRepository : IGrzybiarzRepository
{
    private readonly List<Grzybiarz> _items = [];
    private int _nextId = 1;

    public Task<IReadOnlyList<Grzybiarz>> GetAllAsync(
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Grzybiarz>>(_items.ToList());

    public Task<Grzybiarz?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(user => user.Id == id));

    public Task<Grzybiarz?> GetByIdAnyStatusAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(user => user.Id == id));

    public Task<Grzybiarz?> GetByPendingEmailAsync(string email, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(user => user.PendingEmail == email));

    public Task<Grzybiarz?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(user => user.Email == email));

    public Task<Grzybiarz?> GetByGoogleSubjectAsync(
        string googleSubject,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(user => user.GoogleSubject == googleSubject));

    public Task<IReadOnlyList<Grzybiarz>> ListAsync(
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Grzybiarz>>(
            _items.Where(user => user.EmailConfirmed).ToList());

    public Task<Grzybiarz?> GetByEmailConfirmationTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(
            user => user.EmailConfirmationTokenHash == tokenHash));

    public Task<Grzybiarz?> GetByPasswordResetTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(
            user => user.PasswordResetTokenHash == tokenHash));

    public Task<Grzybiarz> AddAsync(
        Grzybiarz grzybiarz,
        CancellationToken cancellationToken = default)
    {
        grzybiarz.Id = _nextId++;
        _items.Add(grzybiarz);
        return Task.FromResult(grzybiarz);
    }

    public Task<(Grzybiarz User, bool Created, bool AlreadyConfirmed)> UpsertUnconfirmedAsync(
        Grzybiarz candidate,
        CancellationToken cancellationToken = default)
    {
        var existing = _items.SingleOrDefault(user => user.Email == candidate.Email);
        if (existing is not null)
            return Task.FromResult((
                existing,
                Created: false,
                AlreadyConfirmed: existing.EmailConfirmed));

        candidate.Id = _nextId++;
        _items.Add(candidate);
        return Task.FromResult((
            candidate,
            Created: true,
            AlreadyConfirmed: false));
    }

    public Task<Grzybiarz> UpdateAsync(
        Grzybiarz grzybiarz,
        CancellationToken cancellationToken = default)
    {
        var index = _items.FindIndex(user => user.Id == grzybiarz.Id);
        if (index >= 0)
            _items[index] = grzybiarz;
        return Task.FromResult(grzybiarz);
    }

    public Task<(UpdateGrzybiarzRoleResult Result, Grzybiarz? User)> UpdateRoleIfNotLastAdminAsync(
        int id,
        RolaUzytkownika role,
        CancellationToken cancellationToken = default)
    {
        var user = _items.SingleOrDefault(item => item.Id == id);
        if (user is null)
            return Task.FromResult<(UpdateGrzybiarzRoleResult, Grzybiarz?)>((UpdateGrzybiarzRoleResult.NotFound, null));

        if (role != RolaUzytkownika.Admin
            && user.Rola == RolaUzytkownika.Admin
            && !_items.Any(other => other.Id != id && other.EmailConfirmed && other.Rola == RolaUzytkownika.Admin))
            return Task.FromResult<(UpdateGrzybiarzRoleResult, Grzybiarz?)>((UpdateGrzybiarzRoleResult.LastAdmin, null));

        user.UpdateRole(role);
        return Task.FromResult<(UpdateGrzybiarzRoleResult, Grzybiarz?)>((UpdateGrzybiarzRoleResult.Updated, user));
    }

    public Task<DeleteGrzybiarzResult> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var removed = _items.RemoveAll(user => user.Id == id);
        return Task.FromResult(removed > 0
            ? DeleteGrzybiarzResult.Deleted
            : DeleteGrzybiarzResult.NotFound);
    }

    public Task DeleteIfUnconfirmedTokenAsync(
        int id,
        string expectedTokenHash,
        CancellationToken cancellationToken = default)
    {
        _items.RemoveAll(user =>
            user.Id == id
            && !user.EmailConfirmed
            && user.EmailConfirmationTokenHash == expectedTokenHash);
        return Task.CompletedTask;
    }
}
