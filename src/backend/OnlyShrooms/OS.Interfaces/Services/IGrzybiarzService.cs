using System.Security.Claims;
using OS.Model;

namespace OS.Interfaces.Services;

public interface IGrzybiarzService
{
    Task<IReadOnlyList<Grzybiarz>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Grzybiarz> AddAsync(ClaimsPrincipal userIdentity, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Grzybiarz>> ListAsync(CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByIdAnyStatusAsync(int id, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> UpdateProfileAsync(int userId, string imie, string nazwisko, string? email = null, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> UpdateRoleAsync(int userId, RolaUzytkownika role, UserContext caller, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int userId, UserContext caller, CancellationToken cancellationToken = default);
}
