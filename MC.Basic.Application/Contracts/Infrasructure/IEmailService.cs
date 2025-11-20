using MC.Basic.Application.Models.Mail;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Application.Contracts.Infrasructure {
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body, byte[]? attachmentBytes = null, string? attachmentName = null);
        Task SendEmailMessage(string userEmail, string messageText, string? htmlBody);
        Task SendPasswordToUserEmail(string userEmail, string password);
        Task SendPasswordSetupLink(string userEmail, string setupToken, string userName, string origin);
        Task SendOrganisationRejectionEmail(string email, string reason);
    }
}
