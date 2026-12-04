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

    public Task DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        _items.RemoveAll(user => user.Id == id);
        return Task.CompletedTask;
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
