namespace OS.Entities;

public class ZadanieEntity
{
    public int Id { get; set; }

    public string Nazwa { get; set; } = string.Empty;

    public string? Opis { get; set; }

    public int? GrzybobranieId { get; set; }

    public int? CreatedById { get; set; }

    public int? AssignedToId { get; set; }

    public ZadanieStatus Status { get; set; }
}
