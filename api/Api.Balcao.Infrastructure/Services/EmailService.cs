using Api.Balcao.Domain.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Api.Balcao.Infrastructure.Services
{
    /// <summary>
    /// Envia e-mail por SMTP com o MailKit. No computador o servidor é o Mailpit (docker compose),
    /// uma caixa de entrada falsa: nada sai para a internet. No ar, um provedor real (Brevo),
    /// com usuário e senha vindos das variáveis de ambiente.
    /// </summary>
    public class EmailService(IConfiguration configuration, ILogger<EmailService> logger) : IEmailService
    {
        //Domínios reservados (RFC 2606): nunca existem. Os exemplos usam ".test".
        private static readonly string[] DominiosDeTeste = [".test", ".example", ".invalid"];

        public async Task EnviarAsync(string para, string assunto, string html, string texto)
        {
            #region Decidir se o e-mail sai

            var dominio = para[(para.LastIndexOf('@') + 1)..];

            //Sem servidor configurado, o e-mail fica só no log (o resto do sistema funciona igual)
            if (string.IsNullOrWhiteSpace(configuration["SMTP:Host"]))
            {
                logger.LogInformation("E-mail \"{Assunto}\" para {Dominio} não enviado: SMTP não configurado", assunto, dominio);
                return;
            }

            //No ar, mandar para um endereço que não existe só gasta a cota e suja a reputação do remetente
            if (configuration.GetValue<bool>("SMTP:IgnorarEnderecosDeTeste")
                && DominiosDeTeste.Any(reservado => dominio.EndsWith(reservado, StringComparison.OrdinalIgnoreCase)))
            {
                logger.LogInformation("E-mail \"{Assunto}\" para {Dominio} não enviado: endereço de teste", assunto, dominio);
                return;
            }

            #endregion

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

            //Com usuário (Brevo, porta 587): conexão criptografada (STARTTLS) e login.
            //Sem usuário (Mailpit): sem TLS nem senha.
            var usuario = configuration["SMTP:Usuario"];
            var comLogin = !string.IsNullOrWhiteSpace(usuario);

            await smtp.ConnectAsync(
                configuration["SMTP:Host"],
                int.Parse(configuration["SMTP:Port"] ?? "1025"),
                comLogin ? SecureSocketOptions.StartTls : SecureSocketOptions.None);
            if (comLogin)
            {
                await smtp.AuthenticateAsync(usuario, configuration["SMTP:Senha"]);
            }
            await smtp.SendAsync(mensagem);
            await smtp.DisconnectAsync(true);

            logger.LogInformation("E-mail \"{Assunto}\" enviado para {Dominio}", assunto, dominio);

            #endregion
        }
    }
}
