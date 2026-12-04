namespace ASM_System.Application.Interfaces.IServices;

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string recipient, string subject, string body);
}
