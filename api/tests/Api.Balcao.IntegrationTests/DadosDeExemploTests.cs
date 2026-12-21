using Api.Balcao.Application.Services;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Os dados de exemplo passam pelas mesmas regras da API. Se uma migration nova quebrar
    /// os exemplos (ou deixar um saldo negativo), este teste falha no CI, e não na demonstração.
    /// </summary>
    [Collection("Api")]
    public class DadosDeExemploTests(ApiFixture api)
    {
        private const string SenhaDosExemplos = "Balcao@2026";

        [Fact]
        public async Task CriaAsQuatroEmpresasComPedidosEstoqueModulosEEquipe()
        {
            using (var scope = api.Services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<DadosDeExemplo>().CriarEmpresasAsync(SenhaDosExemplos);
            }

            #region Tijolo: a venda baixou o estoque das bebidas

            var tijolo = await LogarAsync(api, "dono@tijolo.test", SenhaDosExemplos);
            var produtosTijolo = await ProdutosPorNomeAsync(tijolo);

            produtosTijolo.Should().HaveCount(7);
            produtosTijolo["Refrigerante lata 350 ml"].GetProperty("saldo").GetDecimal().Should().Be(57);
            produtosTijolo["Água mineral 500 ml"].GetProperty("saldo").GetDecimal().Should().Be(9); //a do pedido cancelado voltou
            produtosTijolo["Água mineral 500 ml"].GetProperty("estoqueBaixo").GetBoolean().Should().BeTrue();
            produtosTijolo["Blend bovino"].GetProperty("saldo").GetDecimal().Should().Be(3.5m);
            produtosTijolo["X-Tudo"].GetProperty("saldo").ValueKind.Should().Be(JsonValueKind.Null);

            var pedidosTijolo = await tijolo.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos");
            pedidosTijolo!.Select(p => p.GetProperty("status").GetString())
                .Should().BeEquivalentTo("Recebido", "EmPreparo", "Cancelado", "Entregue");

            #endregion

            #region Prumo: o orçamento da construtora virou venda

            var prumo = await LogarAsync(api, "dono@prumo.test", SenhaDosExemplos);
            var produtosPrumo = await ProdutosPorNomeAsync(prumo);

            produtosPrumo["Cimento CP-II 50 kg"].GetProperty("saldo").GetDecimal().Should().Be(78);
            produtosPrumo["Vergalhão CA-50 10 mm (12 m)"].GetProperty("estoqueBaixo").GetBoolean().Should().BeTrue();

            var obra = (await prumo.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos?status=Entregue"))!.Single();
            obra.GetProperty("clienteNome").GetString().Should().Be("Construtora Viga Forte");
            obra.GetProperty("total").GetDecimal().Should().Be(6405.00m);

            (await prumo.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos?tipo=Orcamento&status=Aberto"))
                .Should().ContainSingle().Which.GetProperty("clienteNome").GetString().Should().Be("Otávio Ribeiro");

            #endregion

            #region Anilha e Chave Certa: Pedidos e Estoque desligados, Agenda ligada

            foreach (var email in new[] { "dona@anilha.test", "dona@chavecerta.test" })
            {
                var empresa = await LogarAsync(api, email, SenhaDosExemplos);

                (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/modulos"))!
                    .ToDictionary(m => m.GetProperty("modulo").GetString()!, m => m.GetProperty("ativo").GetBoolean())
                    .Should().BeEquivalentTo(new Dictionary<string, bool> { ["Pedidos"] = false, ["Estoque"] = false, ["Agenda"] = true });
                (await empresa.GetAsync("/api/v1/pedidos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
                (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/clientes")).Should().NotBeEmpty();
            }

            #endregion

            #region Equipe: os três papéis na Tijolo e uma pessoa em duas empresas

            var equipe = await tijolo.GetFromJsonAsync<JsonElement>("/api/v1/equipe");
            equipe.GetProperty("membros").EnumerateArray().Select(m => m.GetProperty("perfil").GetString())
                .Should().Equal("Dono", "Gerente", "Gerente", "Atendente");
            equipe.GetProperty("convites").EnumerateArray().Single().GetProperty("email").GetString()
                .Should().Be("novo.atendente@tijolo.test");

            var atendente = await LogarAsync(api, "atendente@tijolo.test", SenhaDosExemplos);
            (await atendente.PostAsJsonAsync("/api/v1/produtos", new { nome = "Teste", preco = 1m, unidade = "un", controlaEstoque = false }))
                .StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await LogarAsync(api, "atendente@prumo.test", SenhaDosExemplos)).Should().NotBeNull();

            var contador = await api.CreateClient().PostAsJsonAsync("/api/v1/usuarios/autenticar",
                new { email = "contador@exemplo.test", senha = SenhaDosExemplos });
            (await contador.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("empresas").EnumerateArray()
                .Select(e => e.GetProperty("empresa").GetString())
                .Should().Equal("Prumo Materiais de Construção", "Tijolo");

            #endregion
        }

        private static async Task<Dictionary<string, JsonElement>> ProdutosPorNomeAsync(HttpClient http)
        {
            var produtos = await http.GetFromJsonAsync<List<JsonElement>>("/api/v1/produtos");
            return produtos!.ToDictionary(p => p.GetProperty("nome").GetString()!);
        }
    }
}
