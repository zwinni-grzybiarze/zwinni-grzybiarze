using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OS.Services;

public sealed class AuthOptions
{
    public const string SectionName = "Jwt";
    public const int MinSecretBytes = 32;

    public string Secret { get; set; } = string.Empty;

    public string Issuer { get; set; } = "OnlyShrooms.Api";

    public string Audience { get; set; } = "OnlyShrooms.Api";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Secret))
            throw new InvalidOperationException("Jwt:Secret is not configured.");

        if (Encoding.UTF8.GetByteCount(Secret) < MinSecretBytes)
            throw new InvalidOperationException(
                $"Jwt:Secret must be at least {MinSecretBytes} bytes long.");
    }

    public SymmetricSecurityKey CreateSigningKey()
        => new(Encoding.UTF8.GetBytes(Secret));
}
