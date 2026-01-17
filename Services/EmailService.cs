using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace DoAnCoSo.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string subject, string message)
        {
            var emailSettings = _configuration.GetSection("EmailSettings");

            var mail = "smtp.gmail.com";
            var port = 587;
            var senderEmail = emailSettings["SenderEmail"];
            var password = emailSettings["Password"];
            var adminEmail = emailSettings["AdminEmail"];

            var client = new SmtpClient(mail, port)
            {
                Credentials = new NetworkCredential(senderEmail, password),
                EnableSsl = true
            };

            var mailMessage = new MailMessage(senderEmail, adminEmail, subject, message)
            {
                IsBodyHtml = true
            };

            await client.SendMailAsync(mailMessage);
        }
    }
}