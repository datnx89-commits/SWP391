using System.Net.Http.Headers;
using ASM_System.Application.Common;

namespace ASM_System.Web.Services.Implement;

public sealed class ApiAuthHeaderHandler(
    IHttpContextAccessor httpContextAccessor,
    IConfiguration configuration) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (request.Headers.Authorization is null && user?.Identity?.IsAuthenticated == true)
        {
            var signingKey = configuration["InternalAuth:SigningKey"];
            if (string.IsNullOrWhiteSpace(signingKey))
            {
                throw new InvalidOperationException("InternalAuth:SigningKey is not configured.");
            }

            var issuer = configuration["InternalAuth:Issuer"] ?? "ASM_System.Web";
            var audience = configuration["InternalAuth:Audience"] ?? "ASM_System.API";
            var lifetimeMinutes = configuration.GetValue<int?>("InternalAuth:LifetimeMinutes") ?? 30;

            var token = InternalJwtTokenHelper.CreateToken(
                user,
                signingKey,
                issuer,
                audience,
                lifetimeMinutes);

            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return base.SendAsync(request, cancellationToken);
    }
}
