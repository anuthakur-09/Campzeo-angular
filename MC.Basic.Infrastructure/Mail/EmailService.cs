using MC.Basic.Application.Contracts.Infrasructure;
using MimeKit;
using System.Net.Mail;
using MailKit.Net.Smtp;
namespace MC.Basic.Infrastructure.Mail
{
    public class EmailService : IEmailService
    {
        //public EmailSettings _emailSettings{ get;}

        //public EmailService(IOptions<EmailSettings> emailSettings) 
        //{
        //    _emailSettings = emailSettings.Value;
        //}

        //public async Task<bool> SendEmail(Email email) 
        //{
        //    var client = new SendGridClient(_emailSettings.ApiKey);

        //    var subject = email.Subject;
        //    var to = new EmailAddress(email.To);
        //    var body = email.Body;

        //    var from = new EmailAddress 
        //    {
        //        Email = _emailSettings.FromAddress,
        //        Name = _emailSettings.FromName
        //    };

        //    var sendGridMessage = MailHelper.CreateSingleEmail(from, to, subject, body, body );
        //    var response = await client.SendEmailAsync( sendGridMessage );

        //    if (response.StatusCode == System.Net.HttpStatusCode.Accepted ||
        //        response.StatusCode == System.Net.HttpStatusCode.OK) 
        //    {
        //        return true;
        //    }

        //    return false;
        //}

        // You can configure the email settings here
        private readonly string _smtpServer = "smtp.gmail.com";
        private readonly int _smtpPort = 587; // or your provider's SMTP port
        private readonly string _smtpUser = "office@mandavconsultancy.com";
        //private readonly string _smtpPass = "Anay#123@";
        private readonly string _smtpPass = "aouownmhogfobzbc";
        private readonly string _websiteUrl = "http://localhost:4200"; // Your website address

        public async Task SendPasswordToUserEmail(string userEmail, string password)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Campaign Management", _smtpUser));
            message.To.Add(new MailboxAddress("", userEmail));
            message.Subject = "Your Account Details";

            // Build the email body with website URL and password
            message.Body = new TextPart("plain")
            {
                Text = $@"Dear User,

                        Your new password is: {password}

                        You can log in to your account using the following link:
                        {_websiteUrl}/login

                        Please keep your password safe and do not share it with anyone.

                        Best regards,
                        Campaign Management Team"
            };

            using (var client = new MailKit.Net.Smtp.SmtpClient())
            {
                try
                {
                    // Connect to the SMTP server
                    await client.ConnectAsync(_smtpServer, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);

                    // Authenticate with your credentials
                    await client.AuthenticateAsync(_smtpUser, _smtpPass);

                    // Send the email
                    await client.SendAsync(message);
                }
                catch (Exception ex)
                {
                    // Handle any errors
                    Console.WriteLine($"Error sending email: {ex.Message}");
                }
                finally
                {
                    await client.DisconnectAsync(true);
                }
            }
        }

        public async Task SendPasswordSetupLink(string userEmail, string setupToken, string userName, string origin)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("CampZeo", _smtpUser));
            message.To.Add(new MailboxAddress(userName, userEmail));
            message.Subject = "Set Up Your CampZeo Account Password";

            var setupUrl = $"{origin}/set-password?token={setupToken}";

            var htmlMessage = $@"
                <html>
                <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                        <div style='text-align: center; margin-bottom: 30px;'>
                            <h2 style='color: #007bff;'>Welcome to CampZeo!</h2>
                        </div>
                        
                        <p>Dear {userName},</p>
                        
                        <p>Your CampZeo account has been created successfully. To complete your account setup, you need to set your password.</p>
                        
                        <div style='text-align: center; margin: 30px 0;'>
                            <a href='{setupUrl}' style='
                                display: inline-block;
                                padding: 12px 30px;
                                font-size: 16px;
                                color: white;
                                background-color: #007bff;
                                text-decoration: none;
                                border-radius: 5px;
                                font-weight: bold;'>Set Your Password</a>
                        </div>
                        
                        <p><strong>Important Security Notes:</strong></p>
                        <ul>
                            <li>This link will expire in 24 hours for security reasons</li>
                            <li>Choose a strong password that you haven't used elsewhere</li>
                            <li>Never share your password with anyone</li>
                            <li>If you didn't request this account, please contact support immediately</li>
                        </ul>
                        
                        <p>If the button above doesn't work, you can copy and paste this link into your browser:</p>
                        <p style='word-break: break-all; color: #007bff;'>{setupUrl}</p>
                        
                        <p>Best regards,<br/>The CampZeo Team</p>
                        
                        <hr style='margin: 30px 0; border: none; border-top: 1px solid #eee;'>
                        <p style='font-size: 12px; color: #666;'>
                            This is an automated message. Please do not reply to this email.
                        </p>
                    </div>
                </body>
                </html>";

            message.Body = new TextPart("html")
            {
                Text = htmlMessage
            };

            using (var client = new MailKit.Net.Smtp.SmtpClient())
            {
                try
                {
                    // Connect to the SMTP server
                    await client.ConnectAsync(_smtpServer, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);

                    // Authenticate with your credentials
                    await client.AuthenticateAsync(_smtpUser, _smtpPass);

                    // Send the email
                    await client.SendAsync(message);
                }
                catch (Exception ex)
                {
                    // Handle any errors
                    Console.WriteLine($"Error sending email: {ex.Message}");
                }
                finally
                {
                    await client.DisconnectAsync(true);
                }
            }
        }
        public async Task SendEmailMessage(string userEmail, string messageText, string? htmlBody = null)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Campaign Management", _smtpUser));
            message.To.Add(new MailboxAddress("", userEmail));
            message.Subject = "Your Account Details";

            // Build the email body with website URL and password
            message.Body = new TextPart("html")
            {
                Text = messageText
            };

            using (var client = new MailKit.Net.Smtp.SmtpClient())
            {
                try
                {
                    // Connect to the SMTP server
                    await client.ConnectAsync(_smtpServer, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);

                    // Authenticate with your credentials
                    await client.AuthenticateAsync(_smtpUser, _smtpPass);

                    // Send the email
                    await client.SendAsync(message);
                }
                catch (Exception ex)
                {
                    // Handle any errors
                    Console.WriteLine($"Error sending email: {ex.Message}");
                }
                finally
                {
                    await client.DisconnectAsync(true);
                }
            }
        }
        public async Task SendOrganisationRejectionEmail(string email, string reason)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("CampZeo", _smtpUser));
            message.To.Add(new MailboxAddress(email, email));
            message.Subject = "Organisation Registration Rejected";
            var htmlMessage = $@"
                <html>
                <body>
                    <h2>Your Organisation Registration was Rejected</h2>
                    <p>Dear User,</p>
                    <p>Your organisation registration has been rejected for the following reason:</p>
                    <blockquote>{reason}</blockquote>
                    <p>If you have questions, please contact support.</p>
                    <p>Best regards,<br/>The CampZeo Team</p>
                </body>
                </html>";
            message.Body = new TextPart("html") { Text = htmlMessage };
            using (var client = new MailKit.Net.Smtp.SmtpClient())
            {
                try
                {
                    await client.ConnectAsync(_smtpServer, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                    await client.AuthenticateAsync(_smtpUser, _smtpPass);
                    await client.SendAsync(message);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error sending rejection email: {ex.Message}");
                }
                finally
                {
                    await client.DisconnectAsync(true);
                }
            }
        }

        public async Task SendEmailAsync(string to, string subject, string body, byte[]? attachmentBytes = null, string? attachmentName = null)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("CampZeo", _smtpUser));
            message.To.Add(new MailboxAddress("", to));
            message.Subject = subject;

            var builder = new BodyBuilder
            {
                HtmlBody = body
            };

            if (attachmentBytes != null && attachmentName != null)
            {
                builder.Attachments.Add(attachmentName, attachmentBytes);
            }

            message.Body = builder.ToMessageBody();

            using var client = new MailKit.Net.Smtp.SmtpClient();
            try
            {
                await client.ConnectAsync(_smtpServer, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_smtpUser, _smtpPass);
                await client.SendAsync(message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending email: {ex.Message}");
            }
            finally
            {
                await client.DisconnectAsync(true);
            }
        }
    }
}
