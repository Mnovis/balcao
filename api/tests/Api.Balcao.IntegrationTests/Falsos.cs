using Api.Balcao.Domain.Interfaces;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Caixa de e-mail em memória: o teste lê o que "foi enviado" sem Mailpit nem rede.
    /// </summary>
    public class CaixaDeEmailFalsa : IEmailService
    {
        public record Email(string Para, string Assunto, string Html, string Texto);

        private readonly ConcurrentQueue<Email> _emails = new();

        public Task EnviarAsync(string para, string assunto, string html, string texto)
        {
            _emails.Enqueue(new Email(para, assunto, html, texto));
            return Task.CompletedTask;
        }

        public List<Email> Para(string email) => _emails.Where(e => e.Para == email).ToList();

        /// <summary>
        /// Token do link do último e-mail mandado para o endereço (ex.: ".../convite/{token}").
        /// </summary>
        public string TokenDoLink(string email, string caminho) =>
            Regex.Match(Para(email).Last().Texto, $@"/{caminho}/([A-Za-z0-9_-]+)").Groups[1].Value;
    }

    /// <summary>
    /// Fila do Hangfire dos testes. Tarefa "na hora" roda dentro da própria chamada, para o teste
    /// conferir o e-mail logo depois da resposta. Tarefa agendada (lembrete) fica guardada com o
    /// horário, e o teste decide quando rodar, sem esperar 24 horas.
    /// </summary>
    public class FilaNaHora(IServiceScopeFactory scopes) : IBackgroundJobClient
    {
        public record TarefaAgendada(Job Job, DateTime Quando);

        private readonly ConcurrentQueue<TarefaAgendada> _agendadas = new();

        public string Create(Job job, IState state)
        {
            if (state is ScheduledState agendada)
            {
                _agendadas.Enqueue(new TarefaAgendada(job, agendada.EnqueueAt));
            }
            else
            {
                Rodar(job);
            }

            return Guid.NewGuid().ToString();
        }

        /// <summary>
        /// Tarefas agendadas que receberam este id (ex.: o id do horário) entre os argumentos.
        /// </summary>
        public List<TarefaAgendada> Agendadas(Guid id) => _agendadas.Where(t => t.Job.Args.Contains(id)).ToList();

        public void Rodar(Job job)
        {
            using var scope = scopes.CreateScope();
            var tarefa = ActivatorUtilities.CreateInstance(scope.ServiceProvider, job.Type);

            if (job.Method.Invoke(tarefa, job.Args.ToArray()) is Task execucao)
            {
                execucao.GetAwaiter().GetResult();
            }
        }

        public bool ChangeState(string jobId, IState state, string expectedState) => true;
    }
}

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Stripe falso: guarda os checkouts pedidos e devolve as assinaturas que o teste cadastrar.
    /// A conferência da assinatura do aviso é a de verdade (StripePagamentos.LerAviso), com um segredo de teste.
    /// </summary>
    public class StripeFalso : Api.Balcao.Domain.Interfaces.IPagamentos
    {
        public const string SegredoDoWebhook = "whsec_segredo_so_dos_testes";

        public bool Configurado { get; set; } = true;

        public List<(Guid EmpresaId, string? ClienteId, string Email)> Checkouts { get; } = [];

        //O "estado atual no Stripe" que a API busca ao receber um aviso
        public System.Collections.Concurrent.ConcurrentDictionary<string, Api.Balcao.Domain.Models.AssinaturaNoStripe> Assinaturas { get; } = new();

        public Task<string> CriarCheckoutAsync(Guid empresaId, string? clienteId, string email, string urlDeSucesso, string urlDeCancelamento)
        {
            lock (Checkouts) Checkouts.Add((empresaId, clienteId, email));
            return Task.FromResult($"https://checkout.stripe.test/{empresaId}");
        }

        public Task<string> CriarPortalAsync(string clienteId, string urlDeVolta) =>
            Task.FromResult($"https://portal.stripe.test/{clienteId}");

        public Task<Api.Balcao.Domain.Models.AssinaturaNoStripe?> ObterAssinaturaAsync(string assinaturaId) =>
            Task.FromResult(Assinaturas.GetValueOrDefault(assinaturaId));

        public Api.Balcao.Domain.Models.EventoDoStripe LerAviso(string corpo, string cabecalhoDeAssinatura) =>
            Api.Balcao.Infrastructure.Pagamentos.StripePagamentos.LerAviso(corpo, cabecalhoDeAssinatura, SegredoDoWebhook);
    }
}

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Caixa de logs em memória: o Serilog manda para cá tudo que a API registra (ReadFrom.Services).
    /// </summary>
    public class LogsEmMemoria : Serilog.Core.ILogEventSink
    {
        public ConcurrentQueue<Serilog.Events.LogEvent> Eventos { get; } = new();

        public void Emit(Serilog.Events.LogEvent logEvent) => Eventos.Enqueue(logEvent);
    }
}
