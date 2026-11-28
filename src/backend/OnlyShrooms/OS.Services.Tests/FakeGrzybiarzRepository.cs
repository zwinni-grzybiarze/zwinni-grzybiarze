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

    public Task<Grzybiarz?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(user => user.Email == email));

    public Task<Grzybiarz> AddAsync(
        Grzybiarz grzybiarz,
        CancellationToken cancellationToken = default)
    {
        grzybiarz.Id = _nextId++;
        _items.Add(grzybiarz);
        return Task.FromResult(grzybiarz);
    }
}
