using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using System.Net;

namespace Api.Balcao.Application.Tarefas
{
    /// <summary>
    /// Tarefa da fila (Hangfire): manda o link para criar uma senha nova.
    /// </summary>
    public class EnviarRedefinicaoSenhaTarefa(IRedefinicaoSenhaRepository redefinicaoSenhaRepository, IEmailService emailService)
    {
        public async Task ExecutarAsync(Guid redefinicaoId, string link)
        {
            var redefinicao = await redefinicaoSenhaRepository.ObterParaEnvioAsync(redefinicaoId);

            //Já enviado (a tarefa rodou de novo depois de uma falha) ou já usado: não manda outra vez
            if (redefinicao == null || redefinicao.EmailEnviadoEm != null || redefinicao.UsadoEm != null) return;

            var (assunto, html, texto) = MontarEmail(redefinicao.Usuario!.Nome, link);
            await emailService.EnviarAsync(redefinicao.Usuario.Email, assunto, html, texto);

            redefinicao.EmailEnviadoEm = DateTime.UtcNow;
            await redefinicaoSenhaRepository.AtualizarAsync(redefinicao);
        }

        public static (string Assunto, string Html, string Texto) MontarEmail(string nome, string link)
        {
            var validade = RedefinicaoSenha.HorasDeValidade == 1 ? "1 hora" : $"{RedefinicaoSenha.HorasDeValidade} horas";

            var texto = $"""
                Olá, {nome}!

                Recebemos um pedido para criar uma senha nova na sua conta do Balcão.
                Abra o link abaixo (vale por {validade} e só pode ser usado uma vez):
                {link}

                Se não foi você, ignore este e-mail: a senha atual continua valendo.
                """;

            var html = $"""
                <p>Olá, {WebUtility.HtmlEncode(nome)}!</p>
                <p>Recebemos um pedido para criar uma senha nova na sua conta do Balcão.</p>
                <p><a href="{WebUtility.HtmlEncode(link)}">Criar senha nova</a></p>
                <p>O link vale por {validade} e só pode ser usado uma vez.</p>
                <p style="color:#666">Se não foi você, ignore este e-mail: a senha atual continua valendo.</p>
                """;

            return ("Sua senha nova no Balcão", html, texto);
        }
    }
}
