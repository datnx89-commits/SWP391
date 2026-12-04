using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ASM_System.Application.Common;

public static class InternalJwtTokenHelper
{
    private const string HeaderJson = "{\"alg\":\"HS256\",\"typ\":\"JWT\"}";

    private static readonly string[] UserIdClaimTypes =
    [
        ClaimTypes.NameIdentifier,
        "userId",
        "sub"
    ];

    private static readonly string[] RoleClaimTypes =
    [
        ClaimTypes.Role,
        "role",
        "roles"
    ];

    public static string? CreateToken(
        ClaimsPrincipal? user,
        string signingKey,
        string issuer,
        string audience,
        int lifetimeMinutes = 30)
    {
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(signingKey))
        {
            return null;
        }

        var userId = ExtractUserId(user);
        if (!userId.HasValue)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var clampedMinutes = Math.Clamp(lifetimeMinutes, 1, 1440);
        var exp = now + (clampedMinutes * 60L);

        var roles = RoleClaimTypes
            .SelectMany(claimType => user.FindAll(claimType))
            .Select(c => c.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var payload = new JwtPayload
        {
            Sub = userId.Value.ToString(),
            Name = user.FindFirst(ClaimTypes.Name)?.Value ?? user.Identity?.Name ?? string.Empty,
            Email = user.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty,
            Roles = roles,
            Iss = issuer,
            Aud = audience,
            Iat = now,
            Exp = exp
        };

        var headerSegment = Base64UrlEncode(Encoding.UTF8.GetBytes(HeaderJson));
        var payloadSegment = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(payload));
        var signingInput = $"{headerSegment}.{payloadSegment}";
        var signature = ComputeSignature(signingInput, signingKey);

        return $"{signingInput}.{Base64UrlEncode(signature)}";
    }

    public static ClaimsPrincipal? ValidateToken(
        string? token,
        string signingKey,
        string issuer,
        string audience)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(signingKey))
        {
            return null;
        }

        var parts = token.Split('.');
        if (parts.Length != 3)
        {
            return null;
        }

        byte[] headerBytes;
        byte[] payloadBytes;
        byte[] actualSignature;
        try
        {
            headerBytes = Base64UrlDecode(parts[0]);
            payloadBytes = Base64UrlDecode(parts[1]);
            actualSignature = Base64UrlDecode(parts[2]);
        }
        catch (FormatException)
        {
            return null;
        }

        JwtHeader? header;
        JwtPayload? payload;
        try
        {
            header = JsonSerializer.Deserialize<JwtHeader>(headerBytes);
            payload = JsonSerializer.Deserialize<JwtPayload>(payloadBytes);
        }
        catch (JsonException)
        {
            return null;
        }

        if (header is null
            || payload is null
            || !string.Equals(header.Alg, "HS256", StringComparison.Ordinal)
            || !string.Equals(header.Typ, "JWT", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var expectedSignature = ComputeSignature($"{parts[0]}.{parts[1]}", signingKey);
        if (!CryptographicOperations.FixedTimeEquals(expectedSignature, actualSignature))
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (!string.Equals(payload.Iss, issuer, StringComparison.Ordinal)
            || !string.Equals(payload.Aud, audience, StringComparison.Ordinal)
            || payload.Exp <= now
            || !long.TryParse(payload.Sub, out var userId)
            || userId <= 0)
        {
            return null;
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };

        if (!string.IsNullOrWhiteSpace(payload.Name))
        {
            claims.Add(new Claim(ClaimTypes.Name, payload.Name));
        }

        if (!string.IsNullOrWhiteSpace(payload.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, payload.Email));
        }

        if (payload.Roles is not null)
        {
            foreach (var role in payload.Roles.Where(r => !string.IsNullOrWhiteSpace(r)))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        var identity = new ClaimsIdentity(claims, "Bearer", ClaimTypes.Name, ClaimTypes.Role);
        return new ClaimsPrincipal(identity);
    }

    private static long? ExtractUserId(ClaimsPrincipal user)
    {
        foreach (var claimType in UserIdClaimTypes)
        {
            var rawValue = user.FindFirst(claimType)?.Value;
            if (long.TryParse(rawValue, out var parsedId) && parsedId > 0)
            {
                return parsedId;
            }
        }

        return null;
    }

    private static byte[] ComputeSignature(string signingInput, string signingKey)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(signingKey));
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2:
                padded += "==";
                break;
            case 3:
                padded += "=";
                break;
            case 1:
                throw new FormatException("Invalid base64url length.");
        }

        return Convert.FromBase64String(padded);
    }

    private sealed class JwtHeader
    {
        public string? Alg { get; set; }
        public string? Typ { get; set; }
    }

    private sealed class JwtPayload
    {
        public string? Sub { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string[]? Roles { get; set; }
        public string? Iss { get; set; }
        public string? Aud { get; set; }
        public long Iat { get; set; }
        public long Exp { get; set; }
    }
}
