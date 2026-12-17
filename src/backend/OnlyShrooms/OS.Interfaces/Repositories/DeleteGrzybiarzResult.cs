namespace OS.Interfaces.Repositories;

/// <summary>
/// Outcome of an atomic user deletion attempt.
/// </summary>
public enum DeleteGrzybiarzResult
{
    Deleted,
    NotFound,
    SoleOrganizer,
    LastAdmin
}
