using System.ComponentModel.DataAnnotations;

namespace OS.WebApiDto;

public class UpdateGrzybobranieMemberRoleRequest
{
    [Required]
    public RolaWGrzybobraniuDto? Rola { get; set; }
}
