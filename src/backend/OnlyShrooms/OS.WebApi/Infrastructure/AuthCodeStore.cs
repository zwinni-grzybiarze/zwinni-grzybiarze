using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace OS.WebApi.Infrastructure;

public interface IAuthCodeStore
{
    string Store(string token);

    string? Consume(string code);
}

internal sealed class AuthCodeStore(IMemoryCache cache) : IAuthCodeStore
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromSeconds(60);
    private readonly object _gate = new();

    public string Store(string token)
    {
        var code = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        cache.Set(CacheKey(code), token, CodeLifetime);
        return code;
    }

    public string? Consume(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        lock (_gate)
        {
            var key = CacheKey(code);
            if (!cache.TryGetValue(key, out string? token))
                return null;

            cache.Remove(key);
            return token;
        }
    }

    private static string CacheKey(string code) => $"auth-code:{code}";
}
