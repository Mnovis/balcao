using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;

namespace Api.Balcao.Application.Services
{
    public class EstoqueService(
        IProdutoRepository produtoRepository,
        IMovimentoEstoqueRepository movimentoRepository,
        ITransacao transacao) : IEstoqueService
    {
        //Método para lançar uma entrada, saída ou ajuste manual
        public async Task<MovimentoResponse> LancarMovimento(Guid produtoId, MovimentoRequest request)
        {
            var produto = await ObterProdutoOuErro(produtoId);

            #region Montar o movimento e verificar se passa nas validações (FLUENT VALIDATION)

            //Tipo desconhecido vira 0, e o validator responde com a mensagem dos tipos aceitos
            var tipo = Enum.TryParse<TipoMovimento>(request.tipo, ignoreCase: true, out var valor) ? valor : 0;
            var motivo = string.IsNullOrWhiteSpace(request.motivo) ? null : request.motivo.Trim();
            var movimento = MovimentoEstoque.Criar(produto.Id, tipo, request.quantidade, motivo);

            var result = new MovimentoEstoqueValidator().Validate(movimento);
            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }

            #endregion

            if (!produto.ControlaEstoque)
            {
                throw new ConflitoException("Este produto não controla estoque. Ligue o controle no cadastro do produto.");
            }

            #region Gravar com o produto travado, para duas saídas ao mesmo tempo não passarem do saldo

            var saldoAtual = 0m;
            await transacao.ExecutarAsync(async () =>
            {
                await produtoRepository.TravarAsync(produto.Id);
                saldoAtual = await movimentoRepository.ObterSaldoAsync(produto.Id);
                movimento.GarantirSaldoSuficiente(saldoAtual);
                await movimentoRepository.InserirAsync(movimento);
            });

            #endregion

            return ConverterParaResponse(movimento, saldoAtual + movimento.Quantidade);
        }

        //Método para listar o histórico do produto, do mais novo ao mais antigo, com o saldo após cada movimento
        public async Task<List<MovimentoResponse>> ObterMovimentos(Guid produtoId)
        {
            var produto = await ObterProdutoOuErro(produtoId);
            var movimentos = await movimentoRepository.ObterPorProdutoAsync(produto.Id);

            var saldo = 0m;
            return movimentos
                .Select(m => ConverterParaResponse(m, saldo += m.Quantidade))
                .Reverse()
                .ToList();
        }

        #region Métodos auxiliares

        //Mesma resposta para "não existe" e "é de outra empresa", para não revelar que o id existe
        private async Task<Produto> ObterProdutoOuErro(Guid id)
        {
            return await produtoRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Produto não encontrado.");
        }

        private static MovimentoResponse ConverterParaResponse(MovimentoEstoque movimento, decimal saldoApos)
        {
            return new MovimentoResponse(
                    movimento.Id,
                    movimento.Tipo.ToString(),
                    movimento.Quantidade,
                    movimento.Motivo,
                    movimento.PedidoId,
                    movimento.DataCadastro,
                    saldoApos
                );
        }

        #endregion
    }
}
