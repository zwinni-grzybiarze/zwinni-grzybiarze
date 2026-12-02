using OS.Model;

namespace OS.Interfaces.Services;

public interface IGrzybobranieService
{
    Task<IReadOnlyList<Grzybobranie>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Grzybobranie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Grzybobranie> CreateAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default);

    Task<Grzybobranie?> UpdateAsync(int id, Grzybobranie grzybobranie, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Grzybobranie>> GetAllAsync(UserContext user, CancellationToken cancellationToken = default);
    Task<Grzybobranie?> GetByIdAsync(int id, UserContext user, CancellationToken cancellationToken = default);
    Task<Grzybobranie> CreateAsync(Grzybobranie grzybobranie, UserContext user, CancellationToken cancellationToken = default);
    Task<Grzybobranie?> UpdateAsync(int id, Grzybobranie grzybobranie, UserContext user, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GrzybobranieMember>> GetMembersAsync(int grzybobranieId, UserContext user, CancellationToken cancellationToken = default);
    Task<GrzybobranieMember> AddMemberAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, UserContext user, CancellationToken cancellationToken = default);
    Task<bool> UpdateMemberRoleAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, UserContext user, CancellationToken cancellationToken = default);
    Task<bool> RemoveMemberAsync(int grzybobranieId, int grzybiarzId, UserContext user, CancellationToken cancellationToken = default);
}
