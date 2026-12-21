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
        public async Task CriaAsQuatroEmpresasComPedidosEstoqueAgendaFinanceiroModulosEEquipe()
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
                    .Should().BeEquivalentTo(new Dictionary<string, bool> { ["Pedidos"] = false, ["Estoque"] = false, ["Agenda"] = true, ["Financeiro"] = true, ["Relatorios"] = true });
                (await empresa.GetAsync("/api/v1/pedidos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
                (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/clientes")).Should().NotBeEmpty();
            }

            #endregion

            #region Agenda: aulas na Anilha, visitas na Chave Certa e Agenda desligada na Tijolo

            var periodo = $"/api/v1/agendamentos?de={Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(-7).ToString("O"))}" +
                $"&ate={Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(14).ToString("O"))}";

            foreach (var (email, recursos, horarios) in new[] { ("dona@anilha.test", 3, 15), ("dona@chavecerta.test", 3, 7) })
            {
                var empresa = await LogarAsync(api, email, SenhaDosExemplos);

                (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/recursos")).Should().HaveCount(recursos);
                var agenda = await empresa.GetFromJsonAsync<List<JsonElement>>(periodo);
                agenda.Should().HaveCount(horarios);
                agenda!.Count(a => a.GetProperty("status").GetString() == "Cancelado").Should().Be(1);
                agenda.Should().Contain(a => a.GetProperty("status").GetString() == "Concluido");
                agenda.Should().Contain(a => a.GetProperty("status").GetString() == "Marcado");
            }

            (await tijolo.GetAsync("/api/v1/recursos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

            #endregion

            #region Financeiro: pedidos entregues viraram receita, mensalidades da Anilha e vencidos em todas

            var caixaTijolo = await LancamentosAsync(tijolo);
            var vendaTijolo = caixaTijolo.Should().ContainSingle(l => l.GetProperty("pedidoId").ValueKind == JsonValueKind.String).Subject;
            vendaTijolo.GetProperty("valor").GetDecimal().Should().Be(38.90m); //X-Tudo e refrigerante
            vendaTijolo.GetProperty("situacao").GetString().Should().Be("Pago");
            caixaTijolo.Count(l => l.GetProperty("tipo").GetString() == "Despesa").Should().Be(5);

            var caixaPrumo = await LancamentosAsync(prumo);
            caixaPrumo.Should().ContainSingle(l => l.GetProperty("pedidoId").ValueKind == JsonValueKind.String)
                .Which.GetProperty("valor").GetDecimal().Should().Be(6405.00m); //a obra da construtora

            var anilha = await LogarAsync(api, "dona@anilha.test", SenhaDosExemplos);
            (await anilha.GetFromJsonAsync<List<JsonElement>>("/api/v1/mensalidades")).Should().HaveCount(5);
            var caixaAnilha = await LancamentosAsync(anilha);
            caixaAnilha.Count(l => l.GetProperty("categoria").GetString() == "Mensalidade").Should().Be(10);
            caixaAnilha.Should().Contain(l => l.GetProperty("clienteNome").GetString() == "Joana Freitas" && l.GetProperty("situacao").GetString() == "Vencido");

            var caixaChaveCerta = await LancamentosAsync(await LogarAsync(api, "dona@chavecerta.test", SenhaDosExemplos));
            caixaChaveCerta.Select(l => l.GetProperty("situacao").GetString()).Should().Contain(["Pago", "Aberto", "Vencido"]);

            foreach (var caixa in new[] { caixaTijolo, caixaPrumo, caixaAnilha, caixaChaveCerta })
            {
                caixa.Should().Contain(l => l.GetProperty("situacao").GetString() == "Vencido");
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

        //O mês passado, este e o próximo: os exemplos ficam entre 15 dias atrás e 12 dias à frente, mais o mês passado das mensalidades
        private static async Task<List<JsonElement>> LancamentosAsync(HttpClient http)
        {
            var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Sao_Paulo"));
            var todos = new List<JsonElement>();
            foreach (var meses in new[] { -1, 0, 1 })
            {
                todos.AddRange((await http.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={hoje.AddMonths(meses):yyyy-MM}"))!);
            }
            return todos;
        }

        private static async Task<Dictionary<string, JsonElement>> ProdutosPorNomeAsync(HttpClient http)
        {
            var produtos = await http.GetFromJsonAsync<List<JsonElement>>("/api/v1/produtos");
            return produtos!.ToDictionary(p => p.GetProperty("nome").GetString()!);
        }
    }
}
