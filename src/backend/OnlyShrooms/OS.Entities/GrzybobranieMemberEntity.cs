namespace OS.Entities;

public class GrzybobranieMemberEntity
{
    public int GrzybobranieId { get; set; }

    public int GrzybiarzId { get; set; }

    public RolaWGrzybobraniu Rola { get; set; } = RolaWGrzybobraniu.Grzybiarz;

    public DateTime JoinedAtUtc { get; set; }
}
