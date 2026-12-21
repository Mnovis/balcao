using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Pedido e estoque gravam juntos ou nenhum grava, e duas vendas não levam a mesma última unidade.
    /// </summary>
    [Collection("Api")]
    public class PedidosTests(ApiFixture api)
    {
        [Fact]
        public async Task PedidoBaixaOEstoqueComOPrecoDoDiaECancelarDevolve()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Tijolo Pedidos");
            var pao = await CriarProdutoAsync(empresa, "Pão", 3.50m, saldo: 10);
            var lanche = await CriarProdutoAsync(empresa, "X-Tudo", 32.90m, controlaEstoque: false);

            var criado = await CriarPedidoAsync(empresa, "Pedido", null, (pao, 2), (lanche, 1));
            criado.StatusCode.Should().Be(HttpStatusCode.Created);
            var pedido = await criado.Content.ReadFromJsonAsync<JsonElement>();
            pedido.GetProperty("status").GetString().Should().Be("Recebido");
            pedido.GetProperty("total").GetDecimal().Should().Be(39.90m);
            pedido.GetProperty("itens")[0].GetProperty("produtoNome").GetString().Should().Be("Pão");
            (await SaldoAsync(empresa, pao)).Should().Be(8);

            //Mudar o preço depois não muda o pedido
            await empresa.PutAsJsonAsync($"/api/v1/produtos/{pao}", new { nome = "Pão", preco = 9m, unidade = "un", controlaEstoque = true });
            var id = pedido.GetProperty("id").GetGuid();
            (await empresa.GetFromJsonAsync<JsonElement>($"/api/v1/pedidos/{id}")).GetProperty("total").GetDecimal().Should().Be(39.90m);

            (await empresa.PatchAsync($"/api/v1/pedidos/cancelar/{id}", null)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await SaldoAsync(empresa, pao)).Should().Be(10);
        }

        [Fact]
        public async Task PedidoAvancaAteEntregueENaoCancelaDepois()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Tijolo Status");
            var pao = await CriarProdutoAsync(empresa, "Pão", 3.50m, saldo: 5);
            var id = await IdAsync(await CriarPedidoAsync(empresa, "Pedido", null, (pao, 1)));

            var status = new List<string>();
            for (var i = 0; i < 3; i++)
            {
                var resposta = await empresa.PatchAsync($"/api/v1/pedidos/avancar/{id}", null);
                status.Add((await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString()!);
            }
            status.Should().Equal("EmPreparo", "Pronto", "Entregue");

            var cancelar = await empresa.PatchAsync($"/api/v1/pedidos/cancelar/{id}", null);
            cancelar.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await cancelar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()
                .Should().Be("Não é possível cancelar um pedido entregue.");
            (await SaldoAsync(empresa, pao)).Should().Be(4);
        }

        [Fact]
        public async Task OrcamentoNaoBaixaEstoqueAteVirarPedido()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Prumo Orçamento");
            var cimento = await CriarProdutoAsync(empresa, "Cimento", 38.90m, saldo: 20);
            var cliente = await CriarClienteAsync(empresa, new { nome = "Construtora Viga Forte" });

            var criado = await CriarPedidoAsync(empresa, "Orcamento", cliente, (cimento, 10));
            var orcamento = await criado.Content.ReadFromJsonAsync<JsonElement>();
            orcamento.GetProperty("status").GetString().Should().Be("Aberto");
            orcamento.GetProperty("clienteNome").GetString().Should().Be("Construtora Viga Forte");
            (await SaldoAsync(empresa, cimento)).Should().Be(20);

            var id = orcamento.GetProperty("id").GetGuid();
            var convertido = await (await empresa.PatchAsync($"/api/v1/pedidos/converter/{id}", null)).Content.ReadFromJsonAsync<JsonElement>();
            convertido.GetProperty("tipo").GetString().Should().Be("Pedido");
            convertido.GetProperty("status").GetString().Should().Be("Recebido");
            (await SaldoAsync(empresa, cimento)).Should().Be(10);

            (await empresa.PatchAsync($"/api/v1/pedidos/converter/{id}", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task SemEstoqueRetorna409ENadaEGravado()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Tijolo Sem Pão");
            var pao = await CriarProdutoAsync(empresa, "Pão", 3.50m, saldo: 5);
            var carne = await CriarProdutoAsync(empresa, "Carne", 39.90m, saldo: 1);

            //O pão tem saldo, a carne não: nem o pedido nem a saída do pão podem ficar gravados
            var resposta = await CriarPedidoAsync(empresa, "Pedido", null, (pao, 2), (carne, 1.5m));

            resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()
                .Should().Be("Carne: Estoque insuficiente: o saldo é 1 e o movimento tira 1,5.");
            (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos")).Should().BeEmpty();
            (await SaldoAsync(empresa, pao)).Should().Be(5);
        }

        [Fact]
        public async Task DuasVendasDaUltimaUnidadeAoMesmoTempo()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Prumo Última Unidade");
            var betoneira = await CriarProdutoAsync(empresa, "Betoneira", 1890m, saldo: 1);

            var respostas = await Task.WhenAll(
                CriarPedidoAsync(empresa, "Pedido", null, (betoneira, 1)),
                CriarPedidoAsync(empresa, "Pedido", null, (betoneira, 1)));

            respostas.Select(r => r.StatusCode).Should().BeEquivalentTo([HttpStatusCode.Created, HttpStatusCode.Conflict]);
            (await SaldoAsync(empresa, betoneira)).Should().Be(0);
            (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos")).Should().ContainSingle();
        }

        [Fact]
        public async Task DoisCancelamentosAoMesmoTempoDevolvemOEstoqueUmaVezSo()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Tijolo Cancela Duas Vezes");
            var pao = await CriarProdutoAsync(empresa, "Pão", 3.50m, saldo: 10);
            var id = await IdAsync(await CriarPedidoAsync(empresa, "Pedido", null, (pao, 4)));

            var respostas = await Task.WhenAll(
                empresa.PatchAsync($"/api/v1/pedidos/cancelar/{id}", null),
                empresa.PatchAsync($"/api/v1/pedidos/cancelar/{id}", null));

            respostas.Select(r => r.StatusCode).Should().BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.Conflict]);
            (await SaldoAsync(empresa, pao)).Should().Be(10);
        }

        [Fact]
        public async Task ComEstoqueDesligadoOPedidoNaoMexeNoEstoque()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Tijolo Sem Módulo Estoque");
            var pao = await CriarProdutoAsync(empresa, "Pão", 3.50m, saldo: 1);
            (await empresa.PutAsJsonAsync("/api/v1/modulos/estoque", new { ativo = false })).EnsureSuccessStatusCode();

            var id = await IdAsync(await CriarPedidoAsync(empresa, "Pedido", null, (pao, 5)));
            (await empresa.PatchAsync($"/api/v1/pedidos/cancelar/{id}", null)).EnsureSuccessStatusCode();

            (await empresa.PutAsJsonAsync("/api/v1/modulos/estoque", new { ativo = true })).EnsureSuccessStatusCode();
            (await SaldoAsync(empresa, pao)).Should().Be(1);
        }

        [Fact]
        public async Task PedidosDesligadoRetorna403()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Academia Sem Pedidos");
            (await empresa.PutAsJsonAsync("/api/v1/modulos/pedidos", new { ativo = false })).EnsureSuccessStatusCode();

            (await empresa.GetAsync("/api/v1/pedidos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task EmpresaANaoVeNemMudaPedidosDaEmpresaBNemUsaProdutosDela()
        {
            var empresaA = await CriarEmpresaELogarAsync(api, "Empresa A Pedidos");
            var empresaB = await CriarEmpresaELogarAsync(api, "Empresa B Pedidos");
            var produtoDaB = await CriarProdutoAsync(empresaB, "Areia", 120m, saldo: 3);
            var pedidoDaB = await IdAsync(await CriarPedidoAsync(empresaB, "Pedido", null, (produtoDaB, 1)));

            (await empresaA.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos")).Should().BeEmpty();
            (await empresaA.GetAsync($"/api/v1/pedidos/{pedidoDaB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.PatchAsync($"/api/v1/pedidos/cancelar/{pedidoDaB}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);

            var comProdutoDaB = await CriarPedidoAsync(empresaA, "Pedido", null, (produtoDaB, 1));
            comProdutoDaB.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await comProdutoDaB.Content.ReadFromJsonAsync<List<string>>()).Should().Contain("Produto não encontrado.");

            (await SaldoAsync(empresaB, produtoDaB)).Should().Be(2);
        }

        [Fact]
        public async Task PedidoInvalidoRetorna400ComMensagens()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Validação Pedidos");

            var semItens = await empresa.PostAsJsonAsync("/api/v1/pedidos", new { tipo = "Orcamento", itens = Array.Empty<object>() });

            semItens.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await semItens.Content.ReadFromJsonAsync<List<string>>()).Should()
                .Contain("Adicione pelo menos um item.")
                .And.Contain("Informe o cliente do orçamento.");

            var tipoErrado = await empresa.PostAsJsonAsync("/api/v1/pedidos", new { tipo = "Troca" });
            (await tipoErrado.Content.ReadFromJsonAsync<List<string>>()).Should().Contain("Informe o tipo: Pedido ou Orcamento.");
        }

        [Fact]
        public async Task ClienteComPedidoNaoPodeSerExcluido()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Prumo Cliente Com Pedido");
            var cimento = await CriarProdutoAsync(empresa, "Cimento", 38.90m, saldo: 5);
            var cliente = await CriarClienteAsync(empresa, new { nome = "Otávio Ribeiro" });
            await CriarPedidoAsync(empresa, "Orcamento", cliente, (cimento, 2));

            var resposta = await empresa.DeleteAsync($"/api/v1/clientes/{cliente}");

            resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task FiltraPorTipoEStatus()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Prumo Filtros");
            var cimento = await CriarProdutoAsync(empresa, "Cimento", 38.90m, saldo: 50);
            var cliente = await CriarClienteAsync(empresa, new { nome = "Patrícia Gomes" });
            await CriarPedidoAsync(empresa, "Pedido", null, (cimento, 1));
            await CriarPedidoAsync(empresa, "Orcamento", cliente, (cimento, 5));

            (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos?tipo=Orcamento")).Should().ContainSingle()
                .Which.GetProperty("status").GetString().Should().Be("Aberto");
            (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos?status=Recebido")).Should().ContainSingle()
                .Which.GetProperty("tipo").GetString().Should().Be("Pedido");
        }

        #region Atalhos

        internal static async Task<Guid> CriarProdutoAsync(HttpClient http, string nome, decimal preco, decimal saldo = 0, bool controlaEstoque = true)
        {
            var resposta = await http.PostAsJsonAsync("/api/v1/produtos", new { nome, preco, unidade = "un", controlaEstoque });
            var id = await IdAsync(resposta);

            if (saldo > 0)
            {
                (await http.PostAsJsonAsync($"/api/v1/produtos/{id}/movimentos", new { tipo = "Entrada", quantidade = saldo })).EnsureSuccessStatusCode();
            }

            return id;
        }

        internal static Task<HttpResponseMessage> CriarPedidoAsync(HttpClient http, string tipo, Guid? clienteId, params (Guid produtoId, decimal quantidade)[] itens)
        {
            return http.PostAsJsonAsync("/api/v1/pedidos", new
            {
                tipo,
                clienteId,
                itens = itens.Select(i => new { i.produtoId, i.quantidade })
            });
        }

        private static async Task<decimal> SaldoAsync(HttpClient http, Guid produtoId)
        {
            return (await http.GetFromJsonAsync<JsonElement>($"/api/v1/produtos/{produtoId}")).GetProperty("saldo").GetDecimal();
        }

        private static async Task<Guid> IdAsync(HttpResponseMessage resposta)
        {
            resposta.EnsureSuccessStatusCode();
            return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        #endregion
    }
}
