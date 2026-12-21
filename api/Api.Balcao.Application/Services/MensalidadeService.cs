using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;
using FluentValidation.Results;

namespace Api.Balcao.Application.Services
{
    //Nenhum método aqui trata de empresa: o filtro global e o SaveChanges do DataContext cuidam disso
    public class MensalidadeService(
        IMensalidadeRepository mensalidadeRepository,
        ILancamentoRepository lancamentoRepository,
        IClienteRepository clienteRepository) : IMensalidadeService
    {
        //Cadastrar já gera o primeiro mês: o deste mês, ou o do próximo se o dia já passou
        public async Task<MensalidadeResponse> CriarMensalidade(MensalidadeRequest request)
        {
            var mensalidade = new Mensalidade();
            Preencher(mensalidade, request);
            await Validar(mensalidade);

            await mensalidadeRepository.InserirAsync(mensalidade);

            var hoje = HorarioDeBrasilia.Hoje();
            var vencimento = mensalidade.VencimentoNoMesDe(hoje);
            await GerarSeFaltar(mensalidade, vencimento < hoje ? vencimento.AddMonths(1) : vencimento);

            return await ObterMensalidadePorId(mensalidade.Id);
        }

        //Vale para os próximos meses; o que já foi lançado continua como estava
        public async Task<MensalidadeResponse> AtualizarMensalidade(Guid id, MensalidadeRequest request)
        {
            var mensalidade = await ObterMensalidadeOuErro(id);
            Preencher(mensalidade, request);
            await Validar(mensalidade);

            await mensalidadeRepository.AtualizarAsync(mensalidade);

            return await ObterMensalidadePorId(mensalidade.Id);
        }

        //Desativar para de gerar os próximos meses sem apagar os já lançados
        public async Task<MensalidadeResponse> AlterarSituacaoMensalidade(Guid id, bool ativa)
        {
            var mensalidade = await ObterMensalidadeOuErro(id);
            mensalidade.Ativa = ativa;

            await mensalidadeRepository.AtualizarAsync(mensalidade);

            return ConverterParaResponse(mensalidade);
        }

        public async Task<MensalidadeResponse> ObterMensalidadePorId(Guid id)
        {
            return ConverterParaResponse(await ObterMensalidadeOuErro(id));
        }

        public async Task<List<MensalidadeResponse>> ObterTodasMensalidades()
        {
            return (await mensalidadeRepository.ObterTodasAsync()).Select(ConverterParaResponse).ToList();
        }

        public async Task GerarMensalidadesDoMes(DateOnly hoje)
        {
            foreach (var mensalidade in await mensalidadeRepository.ObterAtivasAsync())
            {
                await GerarSeFaltar(mensalidade, mensalidade.VencimentoNoMesDe(hoje));
            }
        }

        #region Métodos auxiliares

        /// <summary>
        /// Nada antes do cadastro (quem entrou dia 20 não deve o dia 10 do mesmo mês) e um lançamento por mês.
        /// O índice único (MENSALIDADE_ID, VENCIMENTO) segura duas execuções ao mesmo tempo.
        /// </summary>
        private async Task GerarSeFaltar(Mensalidade mensalidade, DateOnly vencimento)
        {
            var cadastradaEm = DateOnly.FromDateTime(HorarioDeBrasilia.Converter(mensalidade.DataCadastro));
            if (vencimento < cadastradaEm) return;

            if (await lancamentoRepository.ExisteDaMensalidadeNoMesAsync(mensalidade.Id, vencimento)) return;

            await lancamentoRepository.InserirAsync(mensalidade.GerarLancamento(vencimento));
        }

        //Mesma resposta para "não existe" e "é de outra empresa", para não revelar que o id existe
        private async Task<Mensalidade> ObterMensalidadeOuErro(Guid id)
        {
            return await mensalidadeRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Mensalidade não encontrada.");
        }

        private static void Preencher(Mensalidade mensalidade, MensalidadeRequest request)
        {
            mensalidade.ClienteId = request.clienteId;
            mensalidade.Descricao = request.descricao?.Trim() ?? string.Empty;
            mensalidade.Valor = request.valor;
            mensalidade.DiaVencimento = request.diaVencimento;
        }

        private async Task Validar(Mensalidade mensalidade)
        {
            var result = new MensalidadeValidator().Validate(mensalidade);

            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }

            //Cliente de outra empresa também cai aqui: para quem está logado, ele não existe
            if (await clienteRepository.ObterPorIdAsync(mensalidade.ClienteId) is null)
            {
                throw new ValidationException([new ValidationFailure(string.Empty, "Cliente não encontrado.")]);
            }
        }

        private static MensalidadeResponse ConverterParaResponse(Mensalidade mensalidade) =>
            new(
                mensalidade.Id,
                mensalidade.ClienteId,
                mensalidade.Cliente?.Nome,
                mensalidade.Descricao,
                mensalidade.Valor,
                mensalidade.DiaVencimento,
                mensalidade.Ativa,
                mensalidade.DataCadastro
            );

        #endregion
    }
}
