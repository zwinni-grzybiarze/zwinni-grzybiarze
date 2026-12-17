namespace OS.Interfaces.Repositories;

/// <summary>
/// Outcome of an atomic user role update attempt.
/// </summary>
public enum UpdateGrzybiarzRoleResult
{
    Updated,
    NotFound,
    LastAdmin,
}
