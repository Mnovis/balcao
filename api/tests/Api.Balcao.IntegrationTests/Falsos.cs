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
