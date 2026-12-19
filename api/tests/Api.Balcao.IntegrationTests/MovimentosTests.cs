using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    [Collection("Api")]
    public class MovimentosTests(ApiFixture api)
    {
        [Fact]
        public async Task EntradaAjusteESaidaFormamOSaldoEOHistorico()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Loja Saldo");
            var id = await CriarProdutoAsync(empresa, estoqueMinimo: 3);

            (await LancarAsync(empresa, id, "Entrada", 10, "Compra do fornecedor")).StatusCode.Should().Be(HttpStatusCode.Created);
            (await LancarAsync(empresa, id, "ajuste", -3, "Contagem: 3 sacos rasgados")).StatusCode.Should().Be(HttpStatusCode.Created);
            var saida = await LancarAsync(empresa, id, "Saida", 2.5m, "Uso na obra");
            saida.StatusCode.Should().Be(HttpStatusCode.Created);
            (await saida.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("saldoApos").GetDecimal().Should().Be(4.5m);

            var historico = await empresa.GetFromJsonAsync<List<JsonElement>>($"/api/v1/produtos/{id}/movimentos");
            historico!.Select(m => (m.GetProperty("tipo").GetString(), m.GetProperty("quantidade").GetDecimal(), m.GetProperty("saldoApos").GetDecimal()))
                .Should().Equal(("Saida", -2.5m, 4.5m), ("Ajuste", -3m, 7m), ("Entrada", 10m, 10m));

            var produto = await empresa.GetFromJsonAsync<JsonElement>($"/api/v1/produtos/{id}");
            produto.GetProperty("saldo").GetDecimal().Should().Be(4.5m);
            produto.GetProperty("estoqueBaixo").GetBoolean().Should().BeFalse();
        }

        [Fact]
        public async Task SaidaMaiorQueOSaldoRetorna409ENadaEGravado()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Loja Sem Saldo");
            var id = await CriarProdutoAsync(empresa);
            await LancarAsync(empresa, id, "Entrada", 2, null);

            var resposta = await LancarAsync(empresa, id, "Saida", 3, null);

            resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()
                .Should().Be("Estoque insuficiente: o saldo é 2 e o movimento tira 3.");
            (await empresa.GetFromJsonAsync<List<JsonElement>>($"/api/v1/produtos/{id}/movimentos")).Should().HaveCount(1);
        }

        //Sem a trava do produto, várias saídas leriam o mesmo saldo e todas passariam
        [Fact]
        public async Task SaidasAoMesmoTempoNaoDeixamOSaldoNegativo()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Loja Concorrência");
            var id = await CriarProdutoAsync(empresa);
            await LancarAsync(empresa, id, "Entrada", 5, null);

            var respostas = await Task.WhenAll(Enumerable.Range(0, 10)
                .Select(_ => LancarAsync(empresa, id, "Saida", 1, "Venda")));

            respostas.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(5);
            respostas.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(5);
            (await empresa.GetFromJsonAsync<JsonElement>($"/api/v1/produtos/{id}")).GetProperty("saldo").GetDecimal().Should().Be(0);
        }

        [Fact]
        public async Task EstoqueBaixoApareceNaListaDeProdutos()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Loja Estoque Baixo");
            var id = await CriarProdutoAsync(empresa, estoqueMinimo: 50);
            await LancarAsync(empresa, id, "Entrada", 10, null);

            (await PrimeiroProdutoAsync(empresa)).GetProperty("estoqueBaixo").GetBoolean().Should().BeTrue();

            await LancarAsync(empresa, id, "Entrada", 50, null);

            var produto = await PrimeiroProdutoAsync(empresa);
            produto.GetProperty("saldo").GetDecimal().Should().Be(60);
            produto.GetProperty("estoqueBaixo").GetBoolean().Should().BeFalse();
        }

        [Fact]
        public async Task ProdutoQueNaoControlaEstoqueRecusaMovimentoENaoTemSaldo()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Lanchonete");
            var id = await CriarProdutoAsync(empresa, controlaEstoque: false);

            var resposta = await LancarAsync(empresa, id, "Entrada", 1, null);

            resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
            var produto = await empresa.GetFromJsonAsync<JsonElement>($"/api/v1/produtos/{id}");
            produto.GetProperty("saldo").ValueKind.Should().Be(JsonValueKind.Null);
            produto.GetProperty("estoqueBaixo").GetBoolean().Should().BeFalse();
        }

        [Fact]
        public async Task EmpresaANaoLancaNemLeMovimentosDaEmpresaB()
        {
            var empresaA = await CriarEmpresaELogarAsync(api, "Empresa A Estoque");
            var empresaB = await CriarEmpresaELogarAsync(api, "Empresa B Estoque");
            var idDaB = await CriarProdutoAsync(empresaB);
            await LancarAsync(empresaB, idDaB, "Entrada", 7, null);

            (await LancarAsync(empresaA, idDaB, "Saida", 7, "Tentativa")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.GetAsync($"/api/v1/produtos/{idDaB}/movimentos")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            (await empresaB.GetFromJsonAsync<JsonElement>($"/api/v1/produtos/{idDaB}")).GetProperty("saldo").GetDecimal().Should().Be(7);
        }

        [Fact]
        public async Task EstoqueDesligadoBloqueiaMovimentos()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Loja Estoque Desligado");
            var id = await CriarProdutoAsync(empresa);
            (await empresa.PutAsJsonAsync("/api/v1/modulos/estoque", new { ativo = false })).EnsureSuccessStatusCode();

            (await LancarAsync(empresa, id, "Entrada", 5, null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await empresa.GetAsync($"/api/v1/produtos/{id}/movimentos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task TipoInvalidoRetorna400()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Loja Tipo Errado");
            var id = await CriarProdutoAsync(empresa);

            var resposta = await LancarAsync(empresa, id, "Doacao", 1, null);

            resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await resposta.Content.ReadFromJsonAsync<List<string>>()).Should()
                .Contain("Informe o tipo do movimento: Entrada, Saida ou Ajuste.");
        }

        private static async Task<Guid> CriarProdutoAsync(HttpClient http, decimal estoqueMinimo = 0, bool controlaEstoque = true)
        {
            var resposta = await http.PostAsJsonAsync("/api/v1/produtos", new
            {
                nome = "Cimento CP-II 50 kg",
                preco = 38.90m,
                unidade = "saco",
                estoqueMinimo,
                controlaEstoque
            });
            resposta.EnsureSuccessStatusCode();
            return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        private static Task<HttpResponseMessage> LancarAsync(HttpClient http, Guid produtoId, string tipo, decimal quantidade, string? motivo)
        {
            return http.PostAsJsonAsync($"/api/v1/produtos/{produtoId}/movimentos", new { tipo, quantidade, motivo });
        }

        private static async Task<JsonElement> PrimeiroProdutoAsync(HttpClient http)
        {
            return (await http.GetFromJsonAsync<List<JsonElement>>("/api/v1/produtos"))!.Single();
        }
    }
}
