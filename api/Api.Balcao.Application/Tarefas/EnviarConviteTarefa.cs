using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using System.Net;

namespace Api.Balcao.Application.Tarefas
{
    /// <summary>
    /// Tarefa da fila (Hangfire): manda o e-mail do convite. A API só põe na fila e responde na hora;
    /// o worker roda esta classe e, se o envio falhar, tenta de novo mais tarde.
    /// </summary>
    public class EnviarConviteTarefa(IConviteRepository conviteRepository, IEmailService emailService)
    {
        public async Task ExecutarAsync(Guid conviteId, string link)
        {
            var convite = await conviteRepository.ObterParaEnvioAsync(conviteId);

            //Já enviado (a tarefa rodou de novo depois de uma falha) ou cancelado: não manda outra vez
            if (convite == null || convite.EmailEnviadoEm != null || convite.CanceladoEm != null) return;

            var (assunto, html, texto) = MontarEmail(convite, link);
            await emailService.EnviarAsync(convite.Email, assunto, html, texto);

            convite.EmailEnviadoEm = DateTime.UtcNow;
            await conviteRepository.AtualizarAsync(convite);
        }

        /// <summary>
        /// Texto do e-mail, com o nome da empresa. Em HTML e em texto puro (para leitores sem HTML).
        /// </summary>
        public static (string Assunto, string Html, string Texto) MontarEmail(Convite convite, string link)
        {
            var empresa = convite.Empresa!.Nome;
            var papel = convite.Perfil!.Nome;
            var quem = convite.ConvidadoPor?.Nome ?? "A equipe";
            var validade = $"{Convite.DiasDeValidade} dias";

            var assunto = $"{quem} convidou você para a equipe da {empresa} no Balcão";

            var texto = $"""
                Olá!

                {quem} convidou você para entrar na equipe da {empresa} como {papel}.

                Para aceitar, abra o link abaixo (vale por {validade} e só pode ser usado uma vez):
                {link}

                Se você não esperava este convite, ignore este e-mail.
                """;

            //Nomes vindos do cadastro passam pelo HtmlEncode: um "<script>" no nome vira texto
            var html = $"""
                <p>Olá!</p>
                <p><strong>{WebUtility.HtmlEncode(quem)}</strong> convidou você para entrar na equipe da
                <strong>{WebUtility.HtmlEncode(empresa)}</strong> como {WebUtility.HtmlEncode(papel)}.</p>
                <p><a href="{WebUtility.HtmlEncode(link)}">Aceitar o convite</a></p>
                <p>O link vale por {validade} e só pode ser usado uma vez.</p>
                <p style="color:#666">Se você não esperava este convite, ignore este e-mail.</p>
                """;

            return (assunto, html, texto);
        }
    }
}
