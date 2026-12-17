namespace OS.WebApiDto;

public class GrzybobranieMemberResponse
{
    public int GrzybiarzId { get; set; }

    public string Imie { get; set; } = string.Empty;

    public string Nazwisko { get; set; } = string.Empty;

    public RolaWGrzybobraniuDto Rola { get; set; }

    public DateTime JoinedAtUtc { get; set; }
}
