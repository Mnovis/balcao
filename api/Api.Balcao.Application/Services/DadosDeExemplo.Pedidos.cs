using Api.Balcao.Application.Helpers;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Infrastructure.Contexts;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// Produtos, estoque e pedidos de exemplo. A Tijolo (hamburgueria) mostra a venda baixando o estoque;
    /// a Prumo (material de construção) mostra o orçamento virando venda.
    /// </summary>
    public partial class DadosDeExemplo
    {
        private static void CriarHamburgueria(Lancamentos l, Dictionary<string, Guid> clientes)
        {
            //Lanches feitos na hora: não controlam estoque
            var xTudo = l.Produto("X-Tudo", "LAN-01", 32.90m, 14.00m, "un", 0, controlaEstoque: false);
            var smash = l.Produto("Smash duplo", "LAN-02", 29.90m, 12.50m, "un", 0, controlaEstoque: false);
            var batata = l.Produto("Batata frita (porção)", "POR-01", 18.00m, 5.00m, "un", 0, controlaEstoque: false);

            //Bebidas vendidas como chegam: controlam estoque e baixam a cada pedido
            var refrigerante = l.Produto("Refrigerante lata 350 ml", "BEB-01", 6.00m, 2.80m, "un", 24, controlaEstoque: true);
            var agua = l.Produto("Água mineral 500 ml", "BEB-02", 4.00m, 1.20m, "un", 12, controlaEstoque: true);

            //Insumos da cozinha: controlam estoque, saem por uso (preço de venda zero)
            var pao = l.Produto("Pão de hambúrguer", "INS-01", 0, 0.90m, "un", 50, controlaEstoque: true);
            var blend = l.Produto("Blend bovino", "INS-02", 0, 42.00m, "kg", 5, controlaEstoque: true);

            l.Entrada(refrigerante, 60, "Compra do distribuidor", horasAtras: 72);
            l.Entrada(agua, 10, "Compra do distribuidor", horasAtras: 72);
            l.Entrada(pao, 120, "Padaria parceira", horasAtras: 48);
            l.Entrada(blend, 8, "Açougue", horasAtras: 48);
            l.Saida(pao, 40, "Uso na cozinha", horasAtras: 20);
            l.Saida(blend, 4.5m, "Uso na cozinha", horasAtras: 20); //fica abaixo do mínimo: aparece "estoque baixo"

            var entregue = l.NovoPedido(TipoPedido.Pedido, null, null, horasAtras: 6, (xTudo, 1), (refrigerante, 1));
            l.Avancar(entregue, vezes: 3);

            var cancelado = l.NovoPedido(TipoPedido.Pedido, null, "Cliente desistiu", horasAtras: 5, (smash, 2), (agua, 1));
            l.Cancelar(cancelado, horasAtras: 5); //a água volta para o estoque

            var emPreparo = l.NovoPedido(TipoPedido.Pedido, clientes["Bruno Lima"], "Combo duplo", horasAtras: 1, (smash, 1), (batata, 1), (agua, 1));
            l.Avancar(emPreparo, vezes: 1);

            l.NovoPedido(TipoPedido.Pedido, clientes["Ana Souza"], "Sem cebola", horasAtras: 0, (xTudo, 2), (refrigerante, 2));
        }

        private static void CriarLojaDeMaterial(Lancamentos l, Dictionary<string, Guid> clientes)
        {
            var cimento = l.Produto("Cimento CP-II 50 kg", "CIM-50", 38.90m, 29.00m, "saco", 40, controlaEstoque: true);
            var areia = l.Produto("Areia média", "ARE-M3", 145.00m, 98.00m, "m³", 5, controlaEstoque: true);
            var tijolo = l.Produto("Tijolo cerâmico 8 furos", "TIJ-08", 1.15m, 0.72m, "un", 2000, controlaEstoque: true);
            var vergalhao = l.Produto("Vergalhão CA-50 10 mm (12 m)", "VER-10", 52.90m, 39.00m, "barra", 30, controlaEstoque: true);
            var argamassa = l.Produto("Argamassa AC-II 20 kg", "ARG-20", 24.50m, 15.80m, "saco", 20, controlaEstoque: true);

            l.Entrada(cimento, 120, "Nota fiscal 4521", horasAtras: 96);
            l.Entrada(areia, 12, "Nota fiscal 4522", horasAtras: 96);
            l.Entrada(tijolo, 5000, "Nota fiscal 4523", horasAtras: 96);
            l.Entrada(vergalhao, 25, "Nota fiscal 4524", horasAtras: 96); //chega abaixo do mínimo
            l.Entrada(argamassa, 60, "Nota fiscal 4525", horasAtras: 96);
            l.Ajuste(argamassa, -2, "Contagem: 2 sacos rasgados", horasAtras: 30);

            //Orçamento aprovado pela construtora: virou venda e já foi entregue
            var obra = l.NovoPedido(TipoPedido.Orcamento, clientes["Construtora Viga Forte"], "Obra na Rua das Flores, entrega em 2 viagens", horasAtras: 50,
                (cimento, 40), (areia, 6), (tijolo, 3000), (vergalhao, 10));
            l.Converter(obra, horasAtras: 26);
            l.Avancar(obra, vezes: 3);

            //Venda de balcão pronta para retirada
            var retirada = l.NovoPedido(TipoPedido.Pedido, clientes["Patrícia Gomes"], "Retira amanhã cedo", horasAtras: 3, (argamassa, 4), (cimento, 2));
            l.Avancar(retirada, vezes: 2);

            //Orçamento ainda em aberto: o botão "Virar pedido" aparece na tela
            l.NovoPedido(TipoPedido.Orcamento, clientes["Otávio Ribeiro"], "Reforma da cozinha", horasAtras: 2, (argamassa, 10), (cimento, 5), (areia, 1.5m));
        }

        /// <summary>
        /// Atalhos para gravar os exemplos sem login: todo registro recebe o TenantId da empresa,
        /// e o saldo de cada produto é acompanhado para nenhum exemplo deixar o estoque negativo.
        /// </summary>
        private sealed class Lancamentos(DataContext dataContext, Guid tenantId)
        {
            private readonly DateTime _agora = DateTime.UtcNow;
            private readonly Dictionary<Guid, Produto> _produtos = new();
            private readonly Dictionary<Guid, decimal> _saldos = new();

            public void Desligar(params Modulo[] modulos)
            {
                foreach (var modulo in modulos)
                {
                    dataContext.Add(new ModuloAtivo { TenantId = tenantId, Modulo = modulo, Ativo = false });
                }
            }

            public Produto Produto(string nome, string sku, decimal preco, decimal custo, string unidade, decimal estoqueMinimo, bool controlaEstoque)
            {
                var produto = new Produto
                {
                    TenantId = tenantId,
                    Nome = nome,
                    Sku = sku,
                    Preco = preco,
                    Custo = custo,
                    Unidade = unidade,
                    EstoqueMinimo = estoqueMinimo,
                    ControlaEstoque = controlaEstoque,
                    DataCadastro = _agora.AddDays(-7)
                };
                dataContext.Add(produto);
                _produtos[produto.Id] = produto;
                return produto;
            }

            public void Entrada(Produto produto, decimal quantidade, string motivo, int horasAtras) =>
                Movimento(produto.Id, TipoMovimento.Entrada, quantidade, motivo, horasAtras, null);

            public void Saida(Produto produto, decimal quantidade, string motivo, int horasAtras) =>
                Movimento(produto.Id, TipoMovimento.Saida, quantidade, motivo, horasAtras, null);

            public void Ajuste(Produto produto, decimal quantidade, string motivo, int horasAtras) =>
                Movimento(produto.Id, TipoMovimento.Ajuste, quantidade, motivo, horasAtras, null);

            public Pedido NovoPedido(TipoPedido tipo, Guid? clienteId, string? observacoes, int horasAtras, params (Produto Produto, decimal Quantidade)[] itens)
            {
                var quando = _agora.AddHours(-horasAtras);
                var pedido = Pedido.Criar(tipo, clienteId, observacoes);
                pedido.TenantId = tenantId;
                pedido.DataCadastro = quando;
                pedido.DataAtualizacao = quando;

                foreach (var (produto, quantidade) in itens)
                {
                    pedido.AdicionarItem(produto.Id, quantidade, produto.Preco);
                }
                foreach (var item in pedido.Itens)
                {
                    item.TenantId = tenantId;
                }

                dataContext.Add(pedido);

                if (tipo == TipoPedido.Pedido) BaixarEstoque(pedido, horasAtras);
                return pedido;
            }

            //Como na API: o pedido que chega em Entregue vira receita paga no financeiro
            public void Avancar(Pedido pedido, int vezes)
            {
                for (var i = 0; i < vezes; i++) pedido.Avancar();

                if (pedido.Status != StatusPedido.Entregue) return;
                var receita = Lancamento.DaVenda(pedido.Id, pedido.ClienteId, pedido.Total,
                    HorarioDeBrasilia.Converter(pedido.DataCadastro), HorarioDeBrasilia.Hoje(), _agora);
                receita.TenantId = tenantId;
                dataContext.Add(receita);
            }

            public void Converter(Pedido orcamento, int horasAtras)
            {
                orcamento.ConverterEmPedido();
                BaixarEstoque(orcamento, horasAtras);
            }

            public void Cancelar(Pedido pedido, int horasAtras)
            {
                var baixouEstoque = pedido.Tipo == TipoPedido.Pedido;
                pedido.Cancelar();

                if (!baixouEstoque) return;
                foreach (var item in pedido.Itens.Where(i => _produtos[i.ProdutoId].ControlaEstoque))
                {
                    Movimento(item.ProdutoId, TipoMovimento.Entrada, item.Quantidade, "Cancelamento do pedido", horasAtras, pedido.Id);
                }
            }

            private void BaixarEstoque(Pedido pedido, int horasAtras)
            {
                foreach (var item in pedido.Itens.Where(i => _produtos[i.ProdutoId].ControlaEstoque))
                {
                    Movimento(item.ProdutoId, TipoMovimento.Saida, item.Quantidade, "Venda", horasAtras, pedido.Id);
                }
            }

            private void Movimento(Guid produtoId, TipoMovimento tipo, decimal quantidade, string motivo, int horasAtras, Guid? pedidoId)
            {
                var movimento = MovimentoEstoque.Criar(produtoId, tipo, quantidade, motivo, pedidoId);
                var saldo = _saldos.GetValueOrDefault(produtoId);
                movimento.GarantirSaldoSuficiente(saldo); //um exemplo errado falha aqui, e não no meio da demonstração

                movimento.TenantId = tenantId;
                movimento.DataCadastro = _agora.AddHours(-horasAtras);
                dataContext.Add(movimento);
                _saldos[produtoId] = saldo + movimento.Quantidade;
            }
        }
    }
}
