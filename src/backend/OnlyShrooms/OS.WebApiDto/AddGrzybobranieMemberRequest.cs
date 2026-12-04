using System.ComponentModel.DataAnnotations;

namespace OS.WebApiDto;

public class AddGrzybobranieMemberRequest
{
    [Required]
    public int? GrzybiarzId { get; set; }

    public RolaWGrzybobraniuDto Rola { get; set; } = RolaWGrzybobraniuDto.Grzybiarz;
}
