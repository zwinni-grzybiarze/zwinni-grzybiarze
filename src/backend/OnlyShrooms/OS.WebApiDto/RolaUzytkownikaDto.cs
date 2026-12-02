using System.Text.Json.Serialization;

namespace OS.WebApiDto;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RolaUzytkownikaDto
{
    Uzytkownik,
    Admin,
}
