// Author: Leyang Sun (Identity & Security Specialist) | Email Sender Service Interface Contract` |
namespace Popfetti.Utility
{
    public interface IEmailSender
    {
        Task SendEmailAsync(string email, string subject, string htmlMessage);
    }
}
