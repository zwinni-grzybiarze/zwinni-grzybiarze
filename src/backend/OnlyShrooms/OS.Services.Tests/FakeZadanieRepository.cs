using OS.Interfaces.Repositories;
using OS.Model;

namespace OS.Services.Tests;

internal sealed class FakeZadanieRepository : IZadanieRepository
{
    private readonly List<Zadanie> _items = [];
    private int _nextId = 1;

    public Zadanie? LastAdded { get; private set; }

    public Zadanie? LastUpdated { get; private set; }

    public Task<IReadOnlyList<Zadanie>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Zadanie>>(_items.ToList());

    public Task<IReadOnlyList<Zadanie>> GetAllAsync(
        UserContext user,
        bool assignedToMe = false,
        bool createdByMe = false,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Zadanie> query = _items;
        if (user.Rola != RolaUzytkownika.Admin)
        {
            query = query.Where(item =>
                item.CreatedById == user.UserId || item.AssignedToId == user.UserId);
        }

        if (assignedToMe || createdByMe)
        {
            query = query.Where(item =>
                (assignedToMe && item.AssignedToId == user.UserId)
                || (createdByMe && item.CreatedById == user.UserId));
        }

        return Task.FromResult<IReadOnlyList<Zadanie>>(query.ToList());
    }
    public Task<IReadOnlyList<Zadanie>> GetFilteredAsync(
        int userId,
        bool assignedToMe,
        bool createdByMe,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Zadanie>>(_items
            .Where(item =>
                (assignedToMe && item.AssignedToId == userId)
                || (createdByMe && item.CreatedById == userId))
            .ToList());

    public Task<Zadanie?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(i => i.Id == id));

    public Task<Zadanie> AddAsync(Zadanie zadanie, CancellationToken cancellationToken = default)
    {
        zadanie.Id = _nextId++;
        LastAdded = zadanie;
        _items.Add(zadanie);
        return Task.FromResult(zadanie);
    }

    public Task<Zadanie?> UpdateAsync(
        Zadanie zadanie,
        CancellationToken cancellationToken = default,
        bool updateGrzybobranieId = true,
        bool updateAssignedToId = true,
        int? authorizedCreatedById = null)
    {
        var index = _items.FindIndex(i => i.Id == zadanie.Id);
        if (index < 0)
        {
            return Task.FromResult<Zadanie?>(null);
        }

        var existing = _items[index];
        if (existing.CreatedById is int createdById
            && createdById != authorizedCreatedById)
        {
            return Task.FromResult<Zadanie?>(null);
        }
        if (!updateGrzybobranieId)
        {
            zadanie.GrzybobranieId = existing.GrzybobranieId;
        }
        zadanie.CreatedById = existing.CreatedById;
        if (!updateAssignedToId)
        {
            zadanie.AssignedToId = existing.AssignedToId;
        }

        LastUpdated = zadanie;
        _items[index] = zadanie;
        return Task.FromResult<Zadanie?>(zadanie);
    }
}
