using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;

namespace Api.Balcao.Application.Services
{
    //Nenhum método aqui trata de empresa: o filtro global e o SaveChanges do DataContext cuidam disso
    public class ProdutoService(
        IProdutoRepository produtoRepository,
        IMovimentoEstoqueRepository movimentoRepository) : IProdutoService
    {
        public async Task<ProdutoResponse> CriarProduto(ProdutoRequest request)
        {
            var produto = new Produto();
            PreencherProduto(produto, request);
            await Validar(produto);

            await produtoRepository.InserirAsync(produto);

            return ConverterParaResponse(produto, await movimentoRepository.ObterSaldoAsync(produto.Id));
        }

        public async Task<ProdutoResponse> AtualizarProduto(Guid id, ProdutoRequest request)
        {
            var produto = await ObterProdutoOuErro(id);
            PreencherProduto(produto, request);
            await Validar(produto);

            await produtoRepository.AtualizarAsync(produto);

            return ConverterParaResponse(produto, await movimentoRepository.ObterSaldoAsync(produto.Id));
        }

        //Desativar tira o produto das vendas novas sem apagar o histórico
        public async Task<ProdutoResponse> AlterarSituacaoProduto(Guid id, bool ativo)
        {
            var produto = await ObterProdutoOuErro(id);
            produto.Ativo = ativo;

            await produtoRepository.AtualizarAsync(produto);

            return ConverterParaResponse(produto, await movimentoRepository.ObterSaldoAsync(produto.Id));
        }

        public async Task<ProdutoResponse> ObterProdutoPorId(Guid id)
        {
            var produto = await ObterProdutoOuErro(id);
            return ConverterParaResponse(produto, await movimentoRepository.ObterSaldoAsync(produto.Id));
        }

        public async Task<List<ProdutoResponse>> ObterTodosProdutos()
        {
            var produtos = await produtoRepository.ObterTodosAsync();
            var saldos = await movimentoRepository.ObterSaldosAsync();

            return produtos.Select(p => ConverterParaResponse(p, saldos.GetValueOrDefault(p.Id))).ToList();
        }

        #region Métodos auxiliares

        //Mesma resposta para "não existe" e "é de outra empresa", para não revelar que o id existe
        private async Task<Produto> ObterProdutoOuErro(Guid id)
        {
            return await produtoRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Produto não encontrado.");
        }

        private static void PreencherProduto(Produto produto, ProdutoRequest request)
        {
            produto.Nome = request.nome?.Trim() ?? string.Empty;
            //SKU em maiúsculas, para "abc-1" e "ABC-1" contarem como o mesmo código
            produto.Sku = string.IsNullOrWhiteSpace(request.sku) ? null : request.sku.Trim().ToUpperInvariant();
            produto.Preco = request.preco;
            produto.Custo = request.custo;
            produto.Unidade = request.unidade?.Trim() ?? string.Empty;
            produto.EstoqueMinimo = request.estoqueMinimo;
            produto.ControlaEstoque = request.controlaEstoque;
        }

        private async Task Validar(Produto produto)
        {
            var result = new ProdutoValidator().Validate(produto);

            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }

            //ponytail: dois cadastros com o mesmo SKU no mesmo instante passam por aqui
            //e o segundo cai no índice único (erro 500). Tratar como 409 se isso aparecer na prática.
            if (produto.Sku is not null && await produtoRepository.ExisteSkuAsync(produto.Sku, produto.Id))
            {
                throw new ConflitoException($"Já existe um produto com o SKU {produto.Sku}.");
            }
        }

        private static ProdutoResponse ConverterParaResponse(Produto produto, decimal saldo)
        {
            //Produto que não controla estoque (lanche feito na hora) não tem saldo nem aviso
            var saldoDoProduto = produto.ControlaEstoque ? saldo : (decimal?)null;

            return new ProdutoResponse(
                    produto.Id,
                    produto.Nome,
                    produto.Sku,
                    produto.Preco,
                    produto.Custo,
                    produto.Unidade,
                    produto.EstoqueMinimo,
                    produto.ControlaEstoque,
                    produto.Ativo,
                    produto.DataCadastro,
                    saldoDoProduto,
                    saldoDoProduto <= produto.EstoqueMinimo
                );
        }

        #endregion
    }
}
