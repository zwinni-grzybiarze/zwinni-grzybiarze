using OS.Interfaces.Repositories;
using OS.Model;

namespace OS.Services.Tests;

internal sealed class FakeGrzybobranieRepository : IGrzybobranieRepository
{
    private readonly List<Grzybobranie> _items = [];
    private readonly List<GrzybobranieMember> _members = [];
    private int _nextId = 1;

    public Grzybobranie? LastAdded { get; private set; }

    public Grzybobranie? LastUpdated { get; private set; }

    public Task<IReadOnlyList<Grzybobranie>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Grzybobranie>>(_items.ToList());

    public Task<Grzybobranie?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(i => i.Id == id));

    public Task<Grzybobranie> AddAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default)
    {
        grzybobranie.Id = _nextId++;
        LastAdded = grzybobranie;
        _items.Add(grzybobranie);
        return Task.FromResult(grzybobranie);
    }

    public Task<Grzybobranie?> UpdateAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default)
    {
        LastUpdated = grzybobranie;
        var index = _items.FindIndex(i => i.Id == grzybobranie.Id);
        if (index < 0)
        {
            return Task.FromResult<Grzybobranie?>(null);
        }

        _items[index] = grzybobranie;
        return Task.FromResult<Grzybobranie?>(grzybobranie);
    }

    public Task<IReadOnlyList<Grzybobranie>> GetAllAsync(UserContext user, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Grzybobranie>>(user.Rola == RolaUzytkownika.Admin
            ? _items.ToList()
            : _items.Where(e => _members.Any(m => m.GrzybobranieId == e.Id && m.GrzybiarzId == user.UserId)).ToList());

    public Task<Grzybobranie?> GetByIdAsync(int id, UserContext user, CancellationToken cancellationToken = default)
        => Task.FromResult(user.Rola == RolaUzytkownika.Admin
            ? _items.SingleOrDefault(e => e.Id == id)
            : _items.SingleOrDefault(e => e.Id == id && _members.Any(m => m.GrzybobranieId == id && m.GrzybiarzId == user.UserId)));

    public Task<GrzybobranieMember> AddMemberAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, CancellationToken cancellationToken = default)
    {
        var member = new GrzybobranieMember { GrzybobranieId = grzybobranieId, GrzybiarzId = grzybiarzId, Rola = role, JoinedAtUtc = DateTime.UtcNow };
        _members.Add(member);
        return Task.FromResult(member);
    }

    public Task<IReadOnlyList<GrzybobranieMember>> GetMembersAsync(int grzybobranieId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<GrzybobranieMember>>(_members.Where(m => m.GrzybobranieId == grzybobranieId).ToList());

    public Task<bool> IsMemberAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default)
        => Task.FromResult(_members.Any(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId));

    public Task<bool> IsOrganizerAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default)
        => Task.FromResult(_members.Any(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId && m.Rola == RolaWGrzybobraniu.Organizator));

    public Task<int> CountOrganizersAsync(int grzybobranieId, CancellationToken cancellationToken = default)
        => Task.FromResult(_members.Count(m => m.GrzybobranieId == grzybobranieId && m.Rola == RolaWGrzybobraniu.Organizator));

    public Task<bool> UpdateMemberRoleAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, CancellationToken cancellationToken = default)
    {
        var member = _members.SingleOrDefault(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId);
        if (member is null) return Task.FromResult(false);
        member.Rola = role;
        return Task.FromResult(true);
    }

    public Task<MemberMutationResult> UpdateMemberRoleIfNotLastOrganizerAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, CancellationToken cancellationToken = default)
    {
        var member = _members.SingleOrDefault(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId);
        if (member is null) return Task.FromResult(MemberMutationResult.NotFound);
        if (role != RolaWGrzybobraniu.Organizator && IsLastOrganizer(grzybobranieId, member))
            return Task.FromResult(MemberMutationResult.LastOrganizer);
        member.Rola = role;
        return Task.FromResult(MemberMutationResult.Success);
    }

    public Task<bool> RemoveMemberAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default)
        => Task.FromResult(_members.RemoveAll(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId) > 0);

    public Task<MemberMutationResult> RemoveMemberIfNotLastOrganizerAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default)
    {
        var member = _members.SingleOrDefault(m => m.GrzybobranieId == grzybobranieId && m.GrzybiarzId == grzybiarzId);
        if (member is null) return Task.FromResult(MemberMutationResult.NotFound);
        if (IsLastOrganizer(grzybobranieId, member))
            return Task.FromResult(MemberMutationResult.LastOrganizer);
        _members.Remove(member);
        return Task.FromResult(MemberMutationResult.Success);
    }

    private bool IsLastOrganizer(int grzybobranieId, GrzybobranieMember member)
        => member.Rola == RolaWGrzybobraniu.Organizator
           && !_members.Any(other => other.GrzybobranieId == grzybobranieId
                                     && other.GrzybiarzId != member.GrzybiarzId
                                     && other.Rola == RolaWGrzybobraniu.Organizator);
}
