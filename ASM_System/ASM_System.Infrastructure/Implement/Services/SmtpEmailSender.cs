using System.Net;
using System.Net.Mail;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.Extensions.Configuration;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"]) &&
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:From"]) &&
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Username"]) &&
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Password"]);

    public async Task SendAsync(string recipient, string subject, string body)
    {
        if (!IsConfigured) throw new InvalidOperationException("SMTP chưa được cấu hình.");
        using var message = new MailMessage(configuration["Email:Smtp:From"]!, recipient, subject, body);
        using var client = new SmtpClient(configuration["Email:Smtp:Host"]!,
            int.TryParse(configuration["Email:Smtp:Port"], out var port) ? port : 587)
        {
            EnableSsl = true
        };
        var username = configuration["Email:Smtp:Username"];
        var password = configuration["Email:Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username)) client.Credentials = new NetworkCredential(username, password);
        await client.SendMailAsync(message);
    }
}
