using OS.Model;

namespace OS.Interfaces.Repositories;

public interface IZadanieRepository
{
    Task<IReadOnlyList<Zadanie>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Zadanie>> GetFilteredAsync(
        int userId,
        bool assignedToMe,
        bool createdByMe,
        CancellationToken cancellationToken = default);

    Task<Zadanie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Zadanie> AddAsync(Zadanie zadanie, CancellationToken cancellationToken = default);

    Task<Zadanie?> UpdateAsync(
        Zadanie zadanie,
        CancellationToken cancellationToken = default,
        bool updateGrzybobranieId = true,
        bool updateAssignedToId = true,
        int? authorizedCreatedById = null);
}
