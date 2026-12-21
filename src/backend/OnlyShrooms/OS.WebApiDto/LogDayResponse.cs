namespace OS.WebApiDto;

public class LogDayResponse
{
    public string Date { get; set; } = string.Empty;
    public IReadOnlyList<string> Files { get; set; } = [];
}
