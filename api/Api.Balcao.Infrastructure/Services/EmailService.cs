using Api.Balcao.Domain.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace Api.Balcao.Infrastructure.Services
{
    /// <summary>
    /// Envia e-mail por SMTP com o MailKit. No computador o servidor é o Mailpit (docker compose),
    /// uma caixa de entrada falsa: nada sai para a internet.
    /// </summary>
    public class EmailService(IConfiguration configuration) : IEmailService
    {
        public async Task EnviarAsync(string para, string assunto, string html, string texto)
        {
            #region Montar a mensagem

            var mensagem = new MimeMessage();
            mensagem.From.Add(new MailboxAddress(
                configuration["SMTP:NomeRemetente"] ?? "Balcão",
                configuration["SMTP:Remetente"] ?? "naoresponda@balcao.test"));
            mensagem.To.Add(MailboxAddress.Parse(para));
            mensagem.Subject = assunto;

            //HTML para quem lê com formatação e texto puro para quem não lê
            mensagem.Body = new BodyBuilder { HtmlBody = html, TextBody = texto }.ToMessageBody();

            #endregion

            #region Enviar pelo servidor SMTP

            using var smtp = new SmtpClient();

            //ponytail: sem TLS nem senha, como o Mailpit pede. No ar (etapa 8), o provedor real
            //(Brevo ou Resend) precisa de StartTls e de usuário e senha vindos dos secrets.
            await smtp.ConnectAsync(
                configuration["SMTP:Host"] ?? "localhost",
                int.Parse(configuration["SMTP:Port"] ?? "1025"),
                SecureSocketOptions.None);
            await smtp.SendAsync(mensagem);
            await smtp.DisconnectAsync(true);

            #endregion
        }
    }
}
