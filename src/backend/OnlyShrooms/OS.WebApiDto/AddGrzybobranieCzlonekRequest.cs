using System.Text.Json.Serialization;

namespace OS.WebApiDto;

public class AddGrzybobranieCzlonekRequest
{
    [JsonPropertyName("grzybiarzId")]
    public int GrzybiarzId { get; set; }
}
