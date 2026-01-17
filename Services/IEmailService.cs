using System.Threading.Tasks;

namespace DoAnCoSo.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string subject, string message);
    }
}