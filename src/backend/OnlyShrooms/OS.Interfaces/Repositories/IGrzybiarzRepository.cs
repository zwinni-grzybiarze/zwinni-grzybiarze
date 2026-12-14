using OS.Model;

namespace OS.Interfaces.Repositories;

public interface IGrzybiarzRepository
{
    Task<IReadOnlyList<Grzybiarz>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByIdAnyStatusAsync(int id, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByPendingEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Grzybiarz>> ListAsync(CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByEmailConfirmationTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByPasswordResetTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<Grzybiarz> AddAsync(Grzybiarz grzybiarz, CancellationToken cancellationToken = default);
    Task<(Grzybiarz User, bool Created, bool AlreadyConfirmed)> UpsertUnconfirmedAsync(Grzybiarz candidate, CancellationToken cancellationToken = default);
    Task<Grzybiarz> UpdateAsync(Grzybiarz grzybiarz, CancellationToken cancellationToken = default);
    Task<(UpdateGrzybiarzRoleResult Result, Grzybiarz? User)> UpdateRoleIfNotLastAdminAsync(int id, RolaUzytkownika role, CancellationToken cancellationToken = default);
    Task<DeleteGrzybiarzResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task DeleteIfUnconfirmedTokenAsync(int id, string expectedTokenHash, CancellationToken cancellationToken = default);
}
