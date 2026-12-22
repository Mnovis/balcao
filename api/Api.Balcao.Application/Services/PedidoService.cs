using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Eventos;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;
using FluentValidation.Results;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// Pedidos e orçamentos. As regras de status estão na entidade Pedido; aqui ficam
    /// a transação e o estoque: pedido e movimentos gravam juntos, ou nada grava.
    /// </summary>
    public class PedidoService(
        IPedidoRepository pedidoRepository,
        IProdutoRepository produtoRepository,
        IClienteRepository clienteRepository,
        IMovimentoEstoqueRepository movimentoRepository,
        IModuloAtivoRepository moduloAtivoRepository,
        IEventos eventos,
        ITransacao transacao) : IPedidoService
    {
        //Método para criar um pedido (baixa o estoque na hora) ou um orçamento (não mexe no estoque)
        public async Task<PedidoResponse> CriarPedido(PedidoRequest request)
        {
            #region Montar o pedido com os itens e o preço do dia

            var tipo = Enum.TryParse<TipoPedido>(request.tipo, ignoreCase: true, out var valor) && Enum.IsDefined(valor)
                ? valor
                : throw Erro("Informe o tipo: Pedido ou Orcamento.");

            var observacoes = string.IsNullOrWhiteSpace(request.observacoes) ? null : request.observacoes.Trim();
            var pedido = Pedido.Criar(tipo, request.clienteId, observacoes);

            if (request.clienteId is Guid clienteId && await clienteRepository.ObterPorIdAsync(clienteId) is null)
            {
                throw Erro("Cliente não encontrado.");
            }

            var itens = request.itens ?? [];
            var produtos = (await produtoRepository.ObterPorIdsAsync(itens.Select(i => i.produtoId).Distinct()))
                .ToDictionary(p => p.Id);

            foreach (var item in itens)
            {
                //Produto de outra empresa também cai aqui: para quem está logado, ele não existe
                if (!produtos.TryGetValue(item.produtoId, out var produto))
                    throw Erro("Produto não encontrado.");
                if (!produto.Ativo)
                    throw Erro($"O produto {produto.Nome} está desativado.");

                pedido.AdicionarItem(produto.Id, item.quantidade, produto.Preco);
            }

            #endregion

            #region Verificar se o pedido passa nas validações (FLUENT VALIDATION)

            var result = new PedidoValidator().Validate(pedido);
            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }

            #endregion

            #region Gravar o pedido e a baixa de estoque na mesma transação

            await transacao.ExecutarAsync(async () =>
            {
                //Trava os produtos ANTES de gravar o pedido. O item aponta para o produto (chave estrangeira),
                //e gravar o item já põe uma trava leve na linha do produto: travando depois, dois pedidos
                //ao mesmo tempo ficavam cada um esperando o outro (deadlock).
                var itensDoEstoque = pedido.Tipo == TipoPedido.Pedido ? await TravarProdutos(pedido, produtos) : [];

                await pedidoRepository.InserirAsync(pedido);
                await BaixarEstoque(pedido, produtos, itensDoEstoque);
            });

            #endregion

            return await ConverterParaResponse(pedido);
        }

        //Método para o próximo passo: Recebido, Em preparo, Pronto, Entregue
        public async Task<PedidoResponse> AvancarPedido(Guid id)
        {
            return await AlterarPedido(id, async pedido =>
            {
                pedido.Avancar();

                //Dentro da transação do pedido: se a reação (a receita) falhar, a entrega também não grava
                if (pedido.Status == StatusPedido.Entregue)
                {
                    await eventos.PublicarAsync(new PedidoEntregue(pedido.Id, pedido.ClienteId, pedido.Total, pedido.DataCadastro));
                }
            });
        }

        //Método para cancelar: devolve ao estoque o que o pedido tirou
        public async Task<PedidoResponse> CancelarPedido(Guid id)
        {
            return await AlterarPedido(id, async pedido =>
            {
                pedido.Cancelar();
                await DevolverEstoque(pedido);
            });
        }

        //Método para transformar o orçamento aprovado em pedido, dando baixa no estoque
        public async Task<PedidoResponse> ConverterOrcamento(Guid id)
        {
            return await AlterarPedido(id, async pedido =>
            {
                pedido.ConverterEmPedido();

                var produtos = (await produtoRepository.ObterPorIdsAsync(pedido.Itens.Select(i => i.ProdutoId)))
                    .ToDictionary(p => p.Id);
                await BaixarEstoque(pedido, produtos, await TravarProdutos(pedido, produtos));
            });
        }

        public async Task<PedidoResponse> ObterPedidoPorId(Guid id)
        {
            return await ConverterParaResponse(await ObterPedidoOuErro(id));
        }

        public async Task<List<PedidoResponse>> ObterTodosPedidos(TipoPedido? tipo, StatusPedido? status)
        {
            var pedidos = await pedidoRepository.ObterTodosAsync(tipo, status);
            return await ConverterParaResponse(pedidos);
        }

        #region Métodos auxiliares

        /// <summary>
        /// Trava o pedido, lê a versão mais nova, aplica a mudança e grava, tudo numa transação.
        /// </summary>
        private async Task<PedidoResponse> AlterarPedido(Guid id, Func<Pedido, Task> mudanca)
        {
            Pedido? pedido = null;

            await transacao.ExecutarAsync(async () =>
            {
                await pedidoRepository.TravarAsync(id);
                pedido = await ObterPedidoOuErro(id);

                await mudanca(pedido);
                await pedidoRepository.AtualizarAsync(pedido);
            });

            return await ConverterParaResponse(pedido!);
        }

        /// <summary>
        /// Trava (SELECT ... FOR UPDATE) os produtos que controlam estoque, sempre na mesma ordem (pelo id),
        /// para dois pedidos com os mesmos produtos não ficarem um esperando o outro para sempre (deadlock).
        /// Com o módulo Estoque desligado, o pedido não mexe no estoque.
        /// </summary>
        private async Task<List<ItemPedido>> TravarProdutos(Pedido pedido, Dictionary<Guid, Produto> produtos)
        {
            if (!await moduloAtivoRepository.EstaLigadoAsync(Modulo.Estoque)) return [];

            var itens = pedido.Itens
                .Where(i => produtos[i.ProdutoId].ControlaEstoque)
                .OrderBy(i => i.ProdutoId)
                .ToList();

            foreach (var item in itens)
            {
                await produtoRepository.TravarAsync(item.ProdutoId);
            }

            return itens;
        }

        //Dá a saída dos itens já travados por TravarProdutos, conferindo o saldo de cada um
        private async Task BaixarEstoque(Pedido pedido, Dictionary<Guid, Produto> produtos, List<ItemPedido> itens)
        {
            foreach (var item in itens)
            {
                var produto = produtos[item.ProdutoId];
                var saida = MovimentoEstoque.Criar(produto.Id, TipoMovimento.Saida, item.Quantidade, "Venda", pedido.Id);

                try
                {
                    saida.GarantirSaldoSuficiente(await movimentoRepository.ObterSaldoAsync(produto.Id));
                }
                catch (ConflitoException e)
                {
                    throw new ConflitoException($"{produto.Nome}: {e.Message}");
                }

                await movimentoRepository.InserirAsync(saida);
            }
        }

        /// <summary>
        /// Devolve exatamente o que saiu por este pedido (soma dos movimentos dele),
        /// mesmo que o módulo ou o produto tenham mudado depois da venda.
        /// </summary>
        private async Task DevolverEstoque(Pedido pedido)
        {
            var saidas = (await movimentoRepository.ObterPorPedidoAsync(pedido.Id))
                .GroupBy(m => m.ProdutoId)
                .Select(g => (ProdutoId: g.Key, Quantidade: -g.Sum(m => m.Quantidade)))
                .Where(s => s.Quantidade > 0);

            foreach (var (produtoId, quantidade) in saidas)
            {
                await movimentoRepository.InserirAsync(
                    MovimentoEstoque.Criar(produtoId, TipoMovimento.Entrada, quantidade, "Cancelamento do pedido", pedido.Id));
            }
        }

        //Mesma resposta para "não existe" e "é de outra empresa", para não revelar que o id existe
        private async Task<Pedido> ObterPedidoOuErro(Guid id)
        {
            return await pedidoRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Pedido não encontrado.");
        }

        private static ValidationException Erro(string mensagem)
        {
            return new ValidationException([new ValidationFailure(string.Empty, mensagem)]);
        }

        private async Task<PedidoResponse> ConverterParaResponse(Pedido pedido)
        {
            return (await ConverterParaResponse([pedido])).Single();
        }

        //Busca os nomes de clientes e produtos de uma vez só, em vez de uma consulta por pedido
        private async Task<List<PedidoResponse>> ConverterParaResponse(List<Pedido> pedidos)
        {
            var produtos = (await produtoRepository.ObterPorIdsAsync(pedidos.SelectMany(p => p.Itens).Select(i => i.ProdutoId).Distinct()))
                .ToDictionary(p => p.Id);
            var clientes = (await clienteRepository.ObterPorIdsAsync(pedidos.Where(p => p.ClienteId != null).Select(p => p.ClienteId!.Value).Distinct()))
                .ToDictionary(c => c.Id, c => c.Nome);

            return pedidos.Select(pedido => new PedidoResponse(
                    pedido.Id,
                    pedido.Tipo.ToString(),
                    pedido.Status.ToString(),
                    pedido.ClienteId,
                    pedido.ClienteId is Guid clienteId ? clientes.GetValueOrDefault(clienteId) : null,
                    pedido.Observacoes,
                    pedido.Total,
                    pedido.DataCadastro,
                    pedido.DataAtualizacao,
                    pedido.Itens.Select(item => new ItemPedidoResponse(
                            item.ProdutoId,
                            produtos[item.ProdutoId].Nome,
                            produtos[item.ProdutoId].Unidade,
                            item.Quantidade,
                            item.PrecoUnitario,
                            item.Total
                        )).ToList()
                )).ToList();
        }

        #endregion
    }
}
