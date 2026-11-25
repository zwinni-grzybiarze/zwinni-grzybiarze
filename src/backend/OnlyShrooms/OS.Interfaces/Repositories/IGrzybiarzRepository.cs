using OS.Model;

namespace OS.Interfaces.Repositories;

public interface IGrzybiarzRepository
{
    Task<Grzybiarz?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Grzybiarz> AddAsync(Grzybiarz grzybiarz, CancellationToken cancellationToken = default);
    Task<Grzybiarz?> UpdateAsync(Grzybiarz grzybiarz, CancellationToken cancellationToken = default);
}
