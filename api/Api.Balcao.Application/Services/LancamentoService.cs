using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;
using FluentValidation.Results;
using System.Globalization;

namespace Api.Balcao.Application.Services
{
    //Nenhum método aqui trata de empresa: o filtro global e o SaveChanges do DataContext cuidam disso
    public class LancamentoService(
        ILancamentoRepository lancamentoRepository,
        IClienteRepository clienteRepository) : ILancamentoService
    {
        public async Task<LancamentoResponse> CriarLancamento(LancamentoRequest request)
        {
            var lancamento = new Lancamento();
            Preencher(lancamento, request);
            await Validar(lancamento);

            await lancamentoRepository.InserirAsync(lancamento);

            return await ObterLancamentoPorId(lancamento.Id);
        }

        public async Task<LancamentoResponse> AtualizarLancamento(Guid id, LancamentoRequest request)
        {
            var lancamento = await ObterLancamentoOuErro(id);
            lancamento.GarantirEditavel("editar");

            Preencher(lancamento, request);
            await Validar(lancamento);

            await lancamentoRepository.AtualizarAsync(lancamento);

            return await ObterLancamentoPorId(lancamento.Id);
        }

        public async Task<LancamentoResponse> ExcluirLancamento(Guid id)
        {
            var lancamento = await ObterLancamentoOuErro(id);
            lancamento.GarantirEditavel("excluir");

            await lancamentoRepository.ExcluirAsync(lancamento);

            return ConverterParaResponse(lancamento, HorarioDeBrasilia.Hoje());
        }

        //Dar baixa: o dinheiro entrou (receita) ou saiu (despesa) agora
        public async Task<LancamentoResponse> PagarLancamento(Guid id)
        {
            var lancamento = await ObterLancamentoOuErro(id);
            lancamento.Pagar(DateTime.UtcNow);

            await lancamentoRepository.AtualizarAsync(lancamento);

            return ConverterParaResponse(lancamento, HorarioDeBrasilia.Hoje());
        }

        public async Task<LancamentoResponse> ObterLancamentoPorId(Guid id)
        {
            return ConverterParaResponse(await ObterLancamentoOuErro(id), HorarioDeBrasilia.Hoje());
        }

        //Filtros opcionais: tipo (Receita, Despesa) e situação (Pago, Aberto, Vencido)
        public async Task<List<LancamentoResponse>> ObterLancamentosDoMes(string? mes, string? tipo, string? situacao)
        {
            var (de, ate) = Mes(mes);
            var hoje = HorarioDeBrasilia.Hoje();

            TipoLancamento? filtroTipo = string.IsNullOrWhiteSpace(tipo) ? null
                : Enum.TryParse<TipoLancamento>(tipo, ignoreCase: true, out var t) && Enum.IsDefined(t) ? t
                : throw Erro("O tipo deve ser Receita ou Despesa.");

            var situacoes = new[] { "Pago", "Aberto", "Vencido" };
            var filtroSituacao = string.IsNullOrWhiteSpace(situacao) ? null
                : situacoes.FirstOrDefault(s => s.Equals(situacao, StringComparison.OrdinalIgnoreCase))
                    ?? throw Erro("A situação deve ser Pago, Aberto ou Vencido.");

            return (await lancamentoRepository.ObterDoPeriodoAsync(de, ate))
                .Where(l => filtroTipo is null || l.Tipo == filtroTipo)
                .Select(l => ConverterParaResponse(l, hoje))
                .Where(l => filtroSituacao is null || l.situacao == filtroSituacao)
                .ToList();
        }

        public async Task<ResumoDoMesResponse> ObterResumoDoMes(string? mes)
        {
            var (de, ate) = Mes(mes);
            var r = await lancamentoRepository.ObterResumoAsync(de, ate, HorarioDeBrasilia.Hoje());

            return new ResumoDoMesResponse(de.ToString("yyyy-MM"), r.Recebido, r.AReceber, r.AReceberVencido,
                r.Pago, r.APagar, r.APagarVencido, r.Recebido - r.Pago);
        }

        #region Métodos auxiliares

        //Mesma resposta para "não existe" e "é de outra empresa", para não revelar que o id existe
        private async Task<Lancamento> ObterLancamentoOuErro(Guid id)
        {
            return await lancamentoRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Lançamento não encontrado.");
        }

        //"2026-12" vira [01/12/2026, 01/01/2027). Sem mês, vale o mês atual de Brasília.
        private static (DateOnly De, DateOnly Ate) Mes(string? mes)
        {
            var hoje = HorarioDeBrasilia.Hoje();

            var de = string.IsNullOrWhiteSpace(mes) ? new DateOnly(hoje.Year, hoje.Month, 1)
                : DateOnly.TryParseExact(mes + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d
                : throw Erro("Informe o mês no formato 2026-12.");

            return (de, de.AddMonths(1));
        }

        private static void Preencher(Lancamento lancamento, LancamentoRequest request)
        {
            //Tipo desconhecido vira 0, e o validator responde com os tipos aceitos
            lancamento.Tipo = Enum.TryParse<TipoLancamento>(request.tipo, ignoreCase: true, out var tipo) && Enum.IsDefined(tipo) ? tipo : 0;
            lancamento.Descricao = request.descricao?.Trim() ?? string.Empty;
            lancamento.Categoria = request.categoria?.Trim() ?? string.Empty;
            lancamento.Valor = request.valor;
            lancamento.Vencimento = request.vencimento;
            lancamento.ClienteId = request.clienteId;
        }

        private async Task Validar(Lancamento lancamento)
        {
            var result = new LancamentoValidator().Validate(lancamento);

            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }

            //Cliente de outra empresa também cai aqui: para quem está logado, ele não existe
            if (lancamento.ClienteId is Guid clienteId && await clienteRepository.ObterPorIdAsync(clienteId) is null)
            {
                throw Erro("Cliente não encontrado.");
            }
        }

        private static ValidationException Erro(string mensagem)
        {
            return new ValidationException([new ValidationFailure(string.Empty, mensagem)]);
        }

        private static LancamentoResponse ConverterParaResponse(Lancamento lancamento, DateOnly hoje) =>
            new(
                lancamento.Id,
                lancamento.Tipo.ToString(),
                lancamento.Descricao,
                lancamento.Categoria,
                lancamento.Valor,
                lancamento.Vencimento,
                lancamento.PagoEm is DateTime pagoEm ? DateTime.SpecifyKind(pagoEm, DateTimeKind.Utc) : null,
                lancamento.Pago ? "Pago" : lancamento.VencidoEm(hoje) ? "Vencido" : "Aberto",
                lancamento.ClienteId,
                lancamento.Cliente?.Nome,
                lancamento.PedidoId,
                lancamento.DataCadastro
            );

        #endregion
    }
}
