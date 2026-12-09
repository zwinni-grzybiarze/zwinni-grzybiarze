using OS.Model;

namespace OS.Interfaces.Services;

public interface IGrzybobranieService
{
    Task<IReadOnlyList<Grzybobranie>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Grzybobranie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Grzybobranie> CreateAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default);

    Task<Grzybobranie?> UpdateAsync(int id, Grzybobranie grzybobranie, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Grzybiarz>?> GetCzlonkowieAsync(
        int grzybobranieId,
        CancellationToken cancellationToken = default);

    Task<bool> IsCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default);

    Task<Grzybiarz?> AddCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default);

    Task<bool> RemoveCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default);
}