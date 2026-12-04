using System.Net.Http.Headers;
using System.Text.Encodings.Web;
using ASM_System.Application.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ASM_System.API.Services;

public sealed class BearerJwtAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var headerValue = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(headerValue))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!AuthenticationHeaderValue.TryParse(headerValue, out var parsed)
            || !string.Equals(parsed.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (string.IsNullOrWhiteSpace(parsed.Parameter))
        {
            return Task.FromResult(AuthenticateResult.Fail("Bearer token is missing."));
        }

        var signingKey = configuration["InternalAuth:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            return Task.FromResult(AuthenticateResult.Fail("InternalAuth:SigningKey is not configured."));
        }

        var issuer = configuration["InternalAuth:Issuer"] ?? "ASM_System.Web";
        var audience = configuration["InternalAuth:Audience"] ?? "ASM_System.API";

        var principal = InternalJwtTokenHelper.ValidateToken(
            parsed.Parameter,
            signingKey,
            issuer,
            audience);

        if (principal is null)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid or expired bearer token."));
        }

        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
