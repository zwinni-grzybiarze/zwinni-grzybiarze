using System.ComponentModel.DataAnnotations;

namespace OS.WebApiDto;

public class UpdateProfileRequest
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(100)]
    public string Imie { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    [StringLength(100)]
    public string Nazwisko { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Email { get; set; }
}
