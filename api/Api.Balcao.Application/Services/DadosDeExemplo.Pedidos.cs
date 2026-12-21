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
        private static void CriarHamburgueria(Lancamentos l, Dictionary<string, Guid> clientes, Random sorteio)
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

            //60 dias de vendas para o painel, todo dia (a hamburgueria abre no domingo), das 11h às 23h
            l.VendasDoHistorico(sorteio, dias: 60, porDia: (4, 9), abre: 11, fecha: 23, abreDomingo: true, [.. clientes.Values],
                (xTudo, 1, 2), (smash, 1, 2), (batata, 1, 2), (refrigerante, 1, 3), (agua, 1, 2));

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

        private static void CriarLojaDeMaterial(Lancamentos l, Dictionary<string, Guid> clientes, Random sorteio)
        {
            var cimento = l.Produto("Cimento CP-II 50 kg", "CIM-50", 38.90m, 29.00m, "saco", 40, controlaEstoque: true);
            var areia = l.Produto("Areia média", "ARE-M3", 145.00m, 98.00m, "m³", 5, controlaEstoque: true);
            var tijolo = l.Produto("Tijolo cerâmico 8 furos", "TIJ-08", 1.15m, 0.72m, "un", 2000, controlaEstoque: true);
            var vergalhao = l.Produto("Vergalhão CA-50 10 mm (12 m)", "VER-10", 52.90m, 39.00m, "barra", 30, controlaEstoque: true);
            var argamassa = l.Produto("Argamassa AC-II 20 kg", "ARG-20", 24.50m, 15.80m, "saco", 20, controlaEstoque: true);

            //60 dias de vendas de balcão para o painel, de segunda a sábado, das 7h às 18h
            l.VendasDoHistorico(sorteio, dias: 60, porDia: (1, 4), abre: 7, fecha: 18, abreDomingo: false, [.. clientes.Values],
                (cimento, 2, 20), (areia, 1, 3), (tijolo, 100, 1500), (vergalhao, 2, 10), (argamassa, 2, 10));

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

            //As linhas dos módulos já existem (a conta nasce com todos desligados): liga só os que o exemplo usa
            public void Ligar(params Modulo[] modulos)
            {
                foreach (var linha in dataContext.Set<ModuloAtivo>().Local.Where(m => m.TenantId == tenantId && modulos.Contains(m.Modulo)))
                {
                    linha.Ativo = true;
                }
            }

            //Pro sem Stripe e sem data de fim, só para os exemplos
            public void ProDeCortesia() =>
                dataContext.Add(new Assinatura { TenantId = tenantId, Plano = Plano.Pro, Status = StatusAssinatura.Ativa });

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
                Movimento(produto.Id, TipoMovimento.Entrada, quantidade, motivo, _agora.AddHours(-horasAtras), null);

            public void Saida(Produto produto, decimal quantidade, string motivo, int horasAtras) =>
                Movimento(produto.Id, TipoMovimento.Saida, quantidade, motivo, _agora.AddHours(-horasAtras), null);

            public void Ajuste(Produto produto, decimal quantidade, string motivo, int horasAtras) =>
                Movimento(produto.Id, TipoMovimento.Ajuste, quantidade, motivo, _agora.AddHours(-horasAtras), null);

            public Pedido NovoPedido(TipoPedido tipo, Guid? clienteId, string? observacoes, int horasAtras, params (Produto Produto, decimal Quantidade)[] itens) =>
                NovoPedidoEm(tipo, clienteId, observacoes, _agora.AddHours(-horasAtras), itens);

            private Pedido NovoPedidoEm(TipoPedido tipo, Guid? clienteId, string? observacoes, DateTime quando, (Produto Produto, decimal Quantidade)[] itens)
            {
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

                if (tipo == TipoPedido.Pedido) BaixarEstoque(pedido, quando);
                return pedido;
            }

            //Como na API: o pedido que chega em Entregue vira receita paga no financeiro
            public void Avancar(Pedido pedido, int vezes)
            {
                for (var i = 0; i < vezes; i++) pedido.Avancar();

                if (pedido.Status != StatusPedido.Entregue) return;
                //Entregue uns 40 minutos depois de feito (ou agora, se o pedido acabou de chegar): a receita cai no dia da entrega
                var entregueEm = pedido.DataCadastro.AddMinutes(40) < _agora ? pedido.DataCadastro.AddMinutes(40) : _agora;
                var receita = Lancamento.DaVenda(pedido.Id, pedido.ClienteId, pedido.Total, HorarioDeBrasilia.Converter(pedido.DataCadastro),
                    DateOnly.FromDateTime(HorarioDeBrasilia.Converter(entregueEm)), entregueEm);
                receita.TenantId = tenantId;
                dataContext.Add(receita);
            }

            /// <summary>
            /// Vendas sorteadas dos últimos dias, para o painel ter histórico. Cada produto com estoque ganha
            /// uma entrada de "Estoque inicial" do tamanho exato do que essas vendas consomem: o saldo de hoje
            /// fica igual ao dos exemplos sem histórico.
            /// </summary>
            public void VendasDoHistorico(Random sorteio, int dias, (int Minimo, int Maximo) porDia, int abre, int fecha, bool abreDomingo,
                Guid[] clientes, params (Produto Produto, int Minimo, int Maximo)[] cardapio)
            {
                var hoje = HorarioDeBrasilia.Hoje();
                var vendas = new List<(DateTime Quando, Guid? ClienteId, (Produto Produto, decimal Quantidade)[] Itens, bool Cancelada)>();

                for (var dia = dias; dia >= 1; dia--)
                {
                    var data = hoje.AddDays(-dia);
                    if (!abreDomingo && data.DayOfWeek == DayOfWeek.Sunday) continue;

                    for (var venda = sorteio.Next(porDia.Minimo, porDia.Maximo + 1); venda > 0; venda--)
                    {
                        var quando = HorarioDeBrasilia.InicioDoDia(data).AddHours(sorteio.Next(abre, fecha)).AddMinutes(sorteio.Next(60));
                        var itens = cardapio.OrderBy(_ => sorteio.Next()).Take(sorteio.Next(1, 4))
                            .Select(c => (c.Produto, (decimal)sorteio.Next(c.Minimo, c.Maximo + 1)))
                            .ToArray();
                        Guid? clienteId = sorteio.Next(3) == 0 ? clientes[sorteio.Next(clientes.Length)] : null; //1 em 3 tem cliente
                        //Só cancela venda sem produto de estoque: o cancelamento devolveria o estoque e mudaria o saldo de hoje
                        var cancelada = sorteio.Next(20) == 0 && itens.All(i => !i.Produto.ControlaEstoque);
                        vendas.Add((quando, clienteId, itens, cancelada));
                    }
                }

                var consumo = vendas.SelectMany(v => v.Itens).Where(i => i.Produto.ControlaEstoque).GroupBy(i => i.Produto);
                foreach (var produto in consumo)
                {
                    Movimento(produto.Key.Id, TipoMovimento.Entrada, produto.Sum(i => i.Quantidade), "Estoque inicial", _agora.AddDays(-(dias + 1)), null);
                }

                foreach (var venda in vendas)
                {
                    var pedido = NovoPedidoEm(TipoPedido.Pedido, venda.ClienteId, null, venda.Quando, venda.Itens);
                    if (venda.Cancelada) Cancelar(pedido, venda.Quando.AddMinutes(10));
                    else Avancar(pedido, vezes: 3);
                }
            }

            public void Converter(Pedido orcamento, int horasAtras)
            {
                orcamento.ConverterEmPedido();
                BaixarEstoque(orcamento, _agora.AddHours(-horasAtras));
            }

            public void Cancelar(Pedido pedido, int horasAtras) => Cancelar(pedido, _agora.AddHours(-horasAtras));

            private void Cancelar(Pedido pedido, DateTime quando)
            {
                var baixouEstoque = pedido.Tipo == TipoPedido.Pedido;
                pedido.Cancelar();

                if (!baixouEstoque) return;
                foreach (var item in pedido.Itens.Where(i => _produtos[i.ProdutoId].ControlaEstoque))
                {
                    Movimento(item.ProdutoId, TipoMovimento.Entrada, item.Quantidade, "Cancelamento do pedido", quando, pedido.Id);
                }
            }

            private void BaixarEstoque(Pedido pedido, DateTime quando)
            {
                foreach (var item in pedido.Itens.Where(i => _produtos[i.ProdutoId].ControlaEstoque))
                {
                    Movimento(item.ProdutoId, TipoMovimento.Saida, item.Quantidade, "Venda", quando, pedido.Id);
                }
            }

            private void Movimento(Guid produtoId, TipoMovimento tipo, decimal quantidade, string motivo, DateTime quando, Guid? pedidoId)
            {
                var movimento = MovimentoEstoque.Criar(produtoId, tipo, quantidade, motivo, pedidoId);
                var saldo = _saldos.GetValueOrDefault(produtoId);
                movimento.GarantirSaldoSuficiente(saldo); //um exemplo errado falha aqui, e não no meio da demonstração

                movimento.TenantId = tenantId;
                movimento.DataCadastro = quando;
                dataContext.Add(movimento);
                _saldos[produtoId] = saldo + movimento.Quantidade;
            }
        }
    }
}
