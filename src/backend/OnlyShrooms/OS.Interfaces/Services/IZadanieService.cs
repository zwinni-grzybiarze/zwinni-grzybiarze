using OS.Model;

namespace OS.Interfaces.Services;

public interface IZadanieService
{
    Task<IReadOnlyList<Zadanie>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Zadanie>> GetFilteredAsync(
        int userId,
        bool assignedToMe,
        bool createdByMe,
        CancellationToken cancellationToken = default);

    Task<Zadanie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Zadanie> CreateAsync(Zadanie zadanie, CancellationToken cancellationToken = default);

    Task<Zadanie?> UpdateAsync(
        int id,
        Zadanie zadanie,
        CancellationToken cancellationToken = default,
        bool updateGrzybobranieId = true,
        bool updateAssignedToId = true,
        int? authorizedCreatedById = null);
    Task<IReadOnlyList<Zadanie>> GetAllAsync(UserContext user, CancellationToken cancellationToken = default);
    Task<Zadanie?> GetByIdAsync(int id, UserContext user, CancellationToken cancellationToken = default);
    Task<Zadanie> CreateAsync(Zadanie zadanie, UserContext user, CancellationToken cancellationToken = default);
    Task<Zadanie?> UpdateAsync(int id, Zadanie zadanie, UserContext user, CancellationToken cancellationToken = default, bool updateGrzybobranieId = true, bool updateAssignedToId = true);
}
