using System.ComponentModel.DataAnnotations;

namespace OS.WebApiDto;

public class FrontendLogEventRequest
{
    [MaxLength(8)]
    public string? EventId { get; set; }

    [MaxLength(16)]
    public string? Level { get; set; }

    [Required]
    [MaxLength(4000)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(16000)]
    public string? Exception { get; set; }

    [MaxLength(128)]
    public string? Logger { get; set; }
}

public class FrontendLogBatchRequest
{
    [MaxLength(20)]
    public List<FrontendLogEventRequest> Events { get; set; } = [];
}
