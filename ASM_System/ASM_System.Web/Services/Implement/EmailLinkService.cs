using ASM_System.Web.Services.Interfaces;

namespace ASM_System.Web.Services.Implement;

public sealed class EmailLinkService(IConfiguration configuration, IWebHostEnvironment environment) : IEmailLinkService
{
    public string? Create(string? actionPath)
    {
        if (string.IsNullOrWhiteSpace(actionPath) ||
            !Uri.TryCreate(configuration["App:PublicBaseUrl"], UriKind.Absolute, out var baseUrl)) return null;
        if (baseUrl.Scheme != Uri.UriSchemeHttps &&
            !(environment.IsDevelopment() && baseUrl.IsLoopback && baseUrl.Scheme == Uri.UriSchemeHttp))
            return null;
        return new Uri(baseUrl, actionPath).ToString();
    }
}
