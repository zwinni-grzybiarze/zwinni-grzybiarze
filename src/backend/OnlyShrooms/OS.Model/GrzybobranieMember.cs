namespace OS.Model;

public class GrzybobranieMember
{
    public int GrzybobranieId { get; set; }

    public int GrzybiarzId { get; set; }

    public string Imie { get; set; } = string.Empty;

    public string Nazwisko { get; set; } = string.Empty;

    public RolaWGrzybobraniu Rola { get; set; } = RolaWGrzybobraniu.Grzybiarz;

    public DateTime JoinedAtUtc { get; set; }

    public void EnsureValid()
    {
        if (GrzybobranieId <= 0)
            throw new ValidationFailedException("GrzybobranieId musi być dodatnie.");
        if (GrzybiarzId <= 0)
            throw new ValidationFailedException("GrzybiarzId musi być dodatnie.");
        if (!Enum.IsDefined(Rola))
            throw new ValidationFailedException("Nieprawidłowa rola w grzybobraniu.");
    }
}
