using System.ComponentModel.DataAnnotations;

namespace OS.WebApiDto;

public class UpdateGrzybiarzRoleRequest
{
    [Required]
    public RolaUzytkownikaDto? Rola { get; set; }
}
