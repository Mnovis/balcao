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
                await scope.ServiceProvider.GetRequiredService<DadosDeExemplo>().CriarEmpresasAsync(SenhaDosExemplos, SenhaDosExemplos);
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
            //Os 60 dias de histórico só têm entregues e cancelados: os pedidos em andamento são os de hoje
            var statusTijolo = pedidosTijolo!.Select(p => p.GetProperty("status").GetString()).ToList();
            statusTijolo.Count(s => s == "Recebido").Should().Be(1);
            statusTijolo.Count(s => s == "EmPreparo").Should().Be(1);
            statusTijolo.Should().Contain(["Entregue", "Cancelado"]);

            #endregion

            #region Prumo: o orçamento da construtora virou venda

            var prumo = await LogarAsync(api, "dono@prumo.test", SenhaDosExemplos);
            var produtosPrumo = await ProdutosPorNomeAsync(prumo);

            produtosPrumo["Cimento CP-II 50 kg"].GetProperty("saldo").GetDecimal().Should().Be(78);
            produtosPrumo["Vergalhão CA-50 10 mm (12 m)"].GetProperty("estoqueBaixo").GetBoolean().Should().BeTrue();

            var obra = (await prumo.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos?status=Entregue"))!
                .Single(p => p.GetProperty("observacoes").GetString() == "Obra na Rua das Flores, entrega em 2 viagens");
            obra.GetProperty("clienteNome").GetString().Should().Be("Construtora Viga Forte");
            obra.GetProperty("total").GetDecimal().Should().Be(6405.00m);

            (await prumo.GetFromJsonAsync<List<JsonElement>>("/api/v1/pedidos?tipo=Orcamento&status=Aberto"))
                .Should().ContainSingle().Which.GetProperty("clienteNome").GetString().Should().Be("Otávio Ribeiro");

            #endregion

            #region Planos: Anilha no Pro com Agenda, Financeiro e Relatórios; Chave Certa no Grátis com Agenda e Financeiro

            foreach (var (email, plano, relatorios) in new[] { ("dona@anilha.test", "Pro", true), ("dona@chavecerta.test", "Gratis", false) })
            {
                var empresa = await LogarAsync(api, email, SenhaDosExemplos);

                (await empresa.GetFromJsonAsync<JsonElement>("/api/v1/assinatura")).GetProperty("plano").GetString().Should().Be(plano);
                (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/modulos"))!
                    .ToDictionary(m => m.GetProperty("modulo").GetString()!, m => m.GetProperty("ativo").GetBoolean())
                    .Should().BeEquivalentTo(new Dictionary<string, bool> { ["Pedidos"] = false, ["Estoque"] = false, ["Agenda"] = true, ["Financeiro"] = true, ["Relatorios"] = relatorios });
                (await empresa.GetAsync("/api/v1/pedidos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
                (await empresa.GetFromJsonAsync<List<JsonElement>>("/api/v1/clientes")).Should().NotBeEmpty();
            }

            //O administrador da plataforma vê as quatro empresas e o plano de cada uma
            var admin = await LogarAsync(api, "admin@balcao.test", SenhaDosExemplos);
            (await admin.GetFromJsonAsync<List<JsonElement>>("/api/v1/admin/empresas"))!
                .Select(e => (Nome: e.GetProperty("nome").GetString()!, Plano: e.GetProperty("plano").GetString()!))
                .Should().Contain(new[] { ("Tijolo", "Pro"), ("Anilha", "Pro"), ("Prumo Materiais de Construção", "Pro"), ("Chave Certa Imóveis", "Gratis") });

            #endregion

            #region Agenda: aulas na Anilha, visitas na Chave Certa e Agenda desligada na Tijolo

            //Da meia-noite de 3 dias atrás em diante: o histórico sorteado vai só até 4 dias atrás
            var hojeEmBrasilia = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Sao_Paulo"));
            var tresDiasAtras = new DateTimeOffset(hojeEmBrasilia.AddDays(-3).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-3));
            var periodo = $"/api/v1/agendamentos?de={Uri.EscapeDataString(tresDiasAtras.ToString("O"))}" +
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
            caixaTijolo.Should().Contain(l => l.GetProperty("pedidoId").ValueKind == JsonValueKind.String
                && l.GetProperty("valor").GetDecimal() == 38.90m && l.GetProperty("situacao").GetString() == "Pago"); //X-Tudo e refrigerante de hoje
            caixaTijolo.Count(l => l.GetProperty("tipo").GetString() == "Despesa").Should().Be(5);

            var caixaPrumo = await LancamentosAsync(prumo);
            caixaPrumo.Should().Contain(l => l.GetProperty("pedidoId").ValueKind == JsonValueKind.String
                && l.GetProperty("valor").GetDecimal() == 6405.00m); //a obra da construtora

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

            #region Painel: 60 dias de histórico, com clientes cadastrados em datas espalhadas

            var ultimos30 = $"/api/v1/relatorios/painel?de={hojeEmBrasilia.AddDays(-29):yyyy-MM-dd}&ate={hojeEmBrasilia:yyyy-MM-dd}";
            var desde61 = $"/api/v1/relatorios/painel?de={hojeEmBrasilia.AddDays(-61):yyyy-MM-dd}&ate={hojeEmBrasilia:yyyy-MM-dd}";

            var painelTijolo = await tijolo.GetFromJsonAsync<JsonElement>(ultimos30);
            DiasComVenda(painelTijolo).Should().BeGreaterThanOrEqualTo(29); //vende todo dia
            painelTijolo.GetProperty("pedidos").GetProperty("maisVendidos").GetArrayLength().Should().Be(5);

            var painelPrumo = await prumo.GetFromJsonAsync<JsonElement>(ultimos30);
            DiasComVenda(painelPrumo).Should().BeGreaterThanOrEqualTo(20); //de segunda a sábado

            var chaveCerta = await LogarAsync(api, "dona@chavecerta.test", SenhaDosExemplos);
            var painelAnilha = await anilha.GetFromJsonAsync<JsonElement>(ultimos30);
            painelAnilha.GetProperty("agenda").GetProperty("ocupacao").GetDouble().Should().BeGreaterThan(0.05);
            painelAnilha.GetProperty("faturamento").GetProperty("total").GetDecimal().Should().BePositive();

            //A Chave Certa está no Grátis e usou os 2 módulos com Agenda e Financeiro: o painel fica para o Pro
            (await chaveCerta.GetAsync(ultimos30)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

            foreach (var (empresa, clientes) in new[] { (tijolo, 6), (anilha, 7), (prumo, 5) })
            {
                var novos = (await empresa.GetFromJsonAsync<JsonElement>(desde61)).GetProperty("clientes");
                novos.GetProperty("novos").GetInt32().Should().Be(clientes);
                novos.GetProperty("porDia").EnumerateArray().Count(d => d.GetProperty("quantidade").GetInt32() > 0).Should().BeGreaterThan(1);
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

        private static int DiasComVenda(JsonElement painel) =>
            painel.GetProperty("faturamento").GetProperty("porDia").EnumerateArray().Count(d => d.GetProperty("valor").GetDecimal() > 0);

        private static async Task<Dictionary<string, JsonElement>> ProdutosPorNomeAsync(HttpClient http)
        {
            var produtos = await http.GetFromJsonAsync<List<JsonElement>>("/api/v1/produtos");
            return produtos!.ToDictionary(p => p.GetProperty("nome").GetString()!);
        }
    }
}
