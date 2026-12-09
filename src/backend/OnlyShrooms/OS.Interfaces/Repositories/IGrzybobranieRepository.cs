using OS.Model;

namespace OS.Interfaces.Repositories;

public interface IGrzybobranieRepository
{
    Task<IReadOnlyList<Grzybobranie>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Grzybobranie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Grzybobranie> AddAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default);

    Task<Grzybobranie?> UpdateAsync(Grzybobranie grzybobranie, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Grzybiarz>> GetCzlonkowieAsync(
        int grzybobranieId,
        CancellationToken cancellationToken = default);

    Task<bool> IsCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default);

    Task<bool> AddCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default);

    Task<bool> RemoveCzlonekAsync(
        int grzybobranieId,
        int grzybiarzId,
        CancellationToken cancellationToken = default);
}
