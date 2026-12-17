using OS.Model;

namespace OS.Interfaces.Repositories;

public interface IGrzybobranieRepository
{
    Task<Grzybobranie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Grzybobranie> AddAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default);

    Task<Grzybobranie?> UpdateAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Grzybobranie>> GetAllAsync(UserContext user, CancellationToken cancellationToken = default);
    Task<Grzybobranie?> GetByIdAsync(int id, UserContext user, CancellationToken cancellationToken = default);
    Task<GrzybobranieMember> AddMemberAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GrzybobranieMember>> GetMembersAsync(int grzybobranieId, CancellationToken cancellationToken = default);
    Task<bool> IsMemberAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default);
    Task<bool> IsOrganizerAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default);
    Task<int> CountOrganizersAsync(int grzybobranieId, CancellationToken cancellationToken = default);
    Task<bool> UpdateMemberRoleAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, CancellationToken cancellationToken = default);
    Task<MemberMutationResult> UpdateMemberRoleIfNotLastOrganizerAsync(int grzybobranieId, int grzybiarzId, RolaWGrzybobraniu role, CancellationToken cancellationToken = default);
    Task<bool> RemoveMemberAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default);
    Task<MemberMutationResult> RemoveMemberIfNotLastOrganizerAsync(int grzybobranieId, int grzybiarzId, CancellationToken cancellationToken = default);
}
