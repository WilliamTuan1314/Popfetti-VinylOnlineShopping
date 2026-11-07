// Author: Leyang Sun (Identity & Security Specialist) | SMTP Email Notification Service` |
using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Popfetti.Utility
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(IConfiguration configuration, ILogger<EmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var server = _configuration["EmailSettings:SmtpServer"] ?? "smtp.qq.com";
            var portStr = _configuration["EmailSettings:SmtpPort"] ?? "587";
            int port = int.TryParse(portStr, out var p) ? p : 587;
            var senderEmail = _configuration["EmailSettings:SenderEmail"] ?? "1928673713@qq.com";
            var senderName = _configuration["EmailSettings:SenderName"] ?? "Popfetti Record Shop";
            var authCode = _configuration["EmailSettings:AuthCode"] ?? "ftzvinaeaodsdbba";
            var enableSsl = bool.TryParse(_configuration["EmailSettings:EnableSsl"], out var ssl) ? ssl : true;

            using var client = new SmtpClient(server, port)
            {
                EnableSsl = enableSsl,
                Credentials = new NetworkCredential(senderEmail, authCode),
                Timeout = 15000
            };

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = subject,
                Body = htmlMessage,
                IsBodyHtml = true
            };
            mailMessage.To.Add(email);

            try
            {
                await client.SendMailAsync(mailMessage);
                _logger.LogInformation("Verification/Notification email sent successfully to {Email} via {Server}:{Port}", email, server, port);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email} via {Server}:{Port}", email, server, port);
                throw;
            }
        }
    }
}
