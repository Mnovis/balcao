using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;
using FluentValidation.Results;
using Hangfire;

namespace Api.Balcao.Application.Services
{
    //Nenhum método aqui trata de empresa: o filtro global e o SaveChanges do DataContext cuidam disso
    public class AgendamentoService(
        IAgendamentoRepository agendamentoRepository,
        IClienteRepository clienteRepository,
        IRecursoRepository recursoRepository,
        IBackgroundJobClient filaDeTarefas) : IAgendamentoService
    {
        //A tela pede uma semana; 42 dias cobrem um mês inteiro com folga, sem trazer o ano todo
        public const int PeriodoMaximoEmDias = 42;

        public async Task<AgendamentoResponse> MarcarAgendamento(AgendamentoRequest request)
        {
            var agendamento = new Agendamento
            {
                ClienteId = request.clienteId,
                RecursoId = request.recursoId,
                Inicio = request.inicio.UtcDateTime,
                Fim = request.fim.UtcDateTime,
                Observacoes = Limpar(request.observacoes)
            };

            await Validar(agendamento);
            await agendamentoRepository.InserirAsync(agendamento);
            AgendarLembrete(agendamento);

            return await ObterAgendamentoPorId(agendamento.Id);
        }

        public async Task<AgendamentoResponse> RemarcarAgendamento(Guid id, AgendamentoRequest request)
        {
            var agendamento = await ObterAgendamentoOuErro(id);

            var inicioAntigo = agendamento.Inicio;
            agendamento.Remarcar(request.clienteId, request.recursoId, request.inicio.UtcDateTime, request.fim.UtcDateTime, Limpar(request.observacoes));

            await Validar(agendamento);
            await agendamentoRepository.AtualizarAsync(agendamento);

            //Início novo, lembrete novo. O lembrete antigo confere o início na hora de rodar e não manda nada.
            if (agendamento.Inicio != inicioAntigo) AgendarLembrete(agendamento);

            return await ObterAgendamentoPorId(agendamento.Id);
        }

        public async Task<AgendamentoResponse> ConcluirAgendamento(Guid id)
        {
            var agendamento = await ObterAgendamentoOuErro(id);
            agendamento.Concluir(DateTime.UtcNow);

            await agendamentoRepository.AtualizarAsync(agendamento);

            return ConverterParaResponse(agendamento);
        }

        public async Task<AgendamentoResponse> CancelarAgendamento(Guid id)
        {
            var agendamento = await ObterAgendamentoOuErro(id);
            agendamento.Cancelar();

            await agendamentoRepository.AtualizarAsync(agendamento);

            return ConverterParaResponse(agendamento);
        }

        public async Task<AgendamentoResponse> ObterAgendamentoPorId(Guid id)
        {
            return ConverterParaResponse(await ObterAgendamentoOuErro(id));
        }

        public async Task<List<AgendamentoResponse>> ObterAgendamentosDoPeriodo(DateTimeOffset de, DateTimeOffset ate, Guid? recursoId)
        {
            if (ate <= de)
                throw Erro("O fim do período precisa ser depois do início.");
            if (ate - de > TimeSpan.FromDays(PeriodoMaximoEmDias))
                throw Erro($"O período pode ter no máximo {PeriodoMaximoEmDias} dias.");

            var agendamentos = await agendamentoRepository.ObterDoPeriodoAsync(de.UtcDateTime, ate.UtcDateTime, recursoId);

            return agendamentos.Select(ConverterParaResponse).ToList();
        }

        #region Métodos auxiliares

        //Mesma resposta para "não existe" e "é de outra empresa", para não revelar que o id existe
        private async Task<Agendamento> ObterAgendamentoOuErro(Guid id)
        {
            return await agendamentoRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Horário não encontrado.");
        }

        private async Task Validar(Agendamento agendamento)
        {
            #region Verificar se o horário passa nas validações (FLUENT VALIDATION)

            var result = new AgendamentoValidator(DateTime.UtcNow).Validate(agendamento);

            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }

            #endregion

            #region Verificar o cliente e o recurso (de outra empresa também cai aqui: para quem está logado, não existe)

            if (await clienteRepository.ObterPorIdAsync(agendamento.ClienteId) is null)
                throw Erro("Cliente não encontrado.");

            var recurso = await recursoRepository.ObterPorIdAsync(agendamento.RecursoId)
                ?? throw Erro("Recurso não encontrado.");
            if (!recurso.Ativo)
                throw Erro($"O recurso {recurso.Nome} está desativado.");

            #endregion

            #region Verificar se o recurso está livre nesse intervalo

            var conflito = await agendamentoRepository.ObterConflitoAsync(agendamento.RecursoId, agendamento.Inicio, agendamento.Fim, agendamento.Id);

            if (conflito is not null)
            {
                throw new ConflitoException($"{recurso.Nome} já tem horário {HorarioDeBrasilia.Intervalo(conflito.Inicio, conflito.Fim)}.");
            }

            #endregion
        }

        //ponytail: quem marca com menos de 24 horas de antecedência não recebe lembrete. Se fizer falta,
        //agendar para "agora" quando faltar menos que isso.
        private void AgendarLembrete(Agendamento agendamento)
        {
            var quando = agendamento.Inicio - EnviarLembreteTarefa.Antecedencia;

            if (quando > DateTime.UtcNow)
            {
                var inicio = agendamento.Inicio;
                filaDeTarefas.Schedule<EnviarLembreteTarefa>(
                    tarefa => tarefa.ExecutarAsync(agendamento.Id, inicio),
                    new DateTimeOffset(DateTime.SpecifyKind(quando, DateTimeKind.Utc)));
            }
        }

        private static string? Limpar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        private static ValidationException Erro(string mensagem)
        {
            return new ValidationException([new ValidationFailure(string.Empty, mensagem)]);
        }

        private static AgendamentoResponse ConverterParaResponse(Agendamento agendamento) =>
            new(
                agendamento.Id,
                agendamento.ClienteId,
                agendamento.Cliente?.Nome ?? string.Empty,
                agendamento.RecursoId,
                agendamento.Recurso?.Nome ?? string.Empty,
                DateTime.SpecifyKind(agendamento.Inicio, DateTimeKind.Utc),
                DateTime.SpecifyKind(agendamento.Fim, DateTimeKind.Utc),
                agendamento.Observacoes,
                agendamento.Status.ToString(),
                agendamento.DataCadastro
            );

        #endregion
    }
}
