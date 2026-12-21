using Api.Balcao.Application.Helpers;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using System.Globalization;
using System.Net;

namespace Api.Balcao.Application.Tarefas
{
    /// <summary>
    /// Tarefa agendada (Hangfire): ao marcar um horário, a API agenda esta tarefa para 24 horas antes,
    /// e o worker a roda na hora certa. Leva junto o início esperado: se o horário foi remarcado
    /// ou cancelado depois, a tarefa antiga não manda nada (a remarcação já agendou outra).
    /// </summary>
    public class EnviarLembreteTarefa(
        IAgendamentoRepository agendamentoRepository,
        IEmpresaRepository empresaRepository,
        IEmailService emailService)
    {
        public static readonly TimeSpan Antecedencia = TimeSpan.FromHours(24);

        public async Task ExecutarAsync(Guid agendamentoId, DateTime inicioEsperado)
        {
            var agendamento = await agendamentoRepository.ObterParaLembreteAsync(agendamentoId);

            if (agendamento is null
                || agendamento.Status != StatusAgendamento.Marcado
                || agendamento.Inicio != inicioEsperado //remarcado: vale o lembrete do horário novo
                || agendamento.LembreteEnviadoEm != null //a tarefa rodou de novo depois de uma falha
                || string.IsNullOrWhiteSpace(agendamento.Cliente?.Email))
            {
                return;
            }

            var empresa = await empresaRepository.ObterPorIdAsync(agendamento.TenantId);

            var (assunto, html, texto) = MontarEmail(empresa!.Nome, agendamento);
            await emailService.EnviarAsync(agendamento.Cliente.Email, assunto, html, texto);

            agendamento.LembreteEnviadoEm = DateTime.UtcNow;
            await agendamentoRepository.AtualizarAsync(agendamento);
        }

        /// <summary>
        /// Texto do e-mail, com a data e a hora em Brasília. Em HTML e em texto puro.
        /// </summary>
        public static (string Assunto, string Html, string Texto) MontarEmail(string empresa, Agendamento agendamento)
        {
            var brasil = new CultureInfo("pt-BR");
            var inicio = HorarioDeBrasilia.Converter(agendamento.Inicio);
            var fim = HorarioDeBrasilia.Converter(agendamento.Fim);

            var dia = inicio.ToString("dd/MM (dddd)", brasil);
            var horario = $"{inicio.ToString("HH:mm", brasil)} às {fim.ToString("HH:mm", brasil)}";
            var cliente = agendamento.Cliente!.Nome;
            var recurso = agendamento.Recurso!.Nome;

            var assunto = $"Lembrete: seu horário na {empresa} em {inicio.ToString("dd/MM", brasil)} às {inicio.ToString("HH:mm", brasil)}";

            var texto = $"""
                Olá, {cliente}!

                Lembrete do seu horário na {empresa}:
                {recurso}, {dia}, das {horario}.

                Se não puder ir, avise a {empresa}.
                """;

            //Nomes vindos do cadastro passam pelo HtmlEncode: um "<script>" no nome vira texto
            var html = $"""
                <p>Olá, {WebUtility.HtmlEncode(cliente)}!</p>
                <p>Lembrete do seu horário na <strong>{WebUtility.HtmlEncode(empresa)}</strong>:</p>
                <p><strong>{WebUtility.HtmlEncode(recurso)}</strong>, {dia}, das {horario}.</p>
                <p style="color:#666">Se não puder ir, avise a {WebUtility.HtmlEncode(empresa)}.</p>
                """;

            return (assunto, html, texto);
        }
    }
}
