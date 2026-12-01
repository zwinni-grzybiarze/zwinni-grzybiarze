namespace OS.WebApiDto;

/// <summary>Minimal identity details used when assigning a task to a user.</summary>
public sealed record GrzybiarzListItemResponse(int GrzybiarzId, string Imie, string Nazwisko);
