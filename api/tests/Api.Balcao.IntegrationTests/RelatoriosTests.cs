using Api.Balcao.Domain.Entities;
using Api.Balcao.Infrastructure.Contexts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// As somas do painel batem, o dia é o de Brasília e cada empresa vê só os próprios números.
    /// </summary>
    [Collection("Api")]
    public class RelatoriosTests(ApiFixture api)
    {
        private static DateOnly HojeEmBrasilia =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Sao_Paulo"));

        [Fact]
        public async Task FaturamentoSomaCentavosNoDiaDeBrasilia()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Painel Dia");
            var noite = await ReceitaPagaAsync(dono, 10.10m);
            var madrugada = await ReceitaPagaAsync(dono, 20.25m);
            var outroDia = await ReceitaPagaAsync(dono, 5.05m);
            var despesa = (await dono.PostAsJsonAsync("/api/v1/lancamentos",
                new { tipo = "Despesa", descricao = "Luz", categoria = "Contas", valor = 99m, vencimento = "2025-03-09" }))
                .Content.ReadFromJsonAsync<JsonElement>().Result.GetProperty("id").GetGuid();
            await dono.PatchAsync($"/api/v1/lancamentos/pagar/{despesa}", null);

            //09/03 às 23:30 de Brasília já é 10/03 em UTC; 10/03 às 00:30 de Brasília ainda é 10/03
            await PagoEmAsync(noite, new DateTime(2025, 3, 10, 2, 30, 0, DateTimeKind.Utc));
            await PagoEmAsync(madrugada, new DateTime(2025, 3, 10, 3, 30, 0, DateTimeKind.Utc));
            await PagoEmAsync(despesa, new DateTime(2025, 3, 10, 12, 0, 0, DateTimeKind.Utc));
            await PagoEmAsync(outroDia, new DateTime(2025, 3, 8, 12, 0, 0, DateTimeKind.Utc)); //período anterior

            var painel = await dono.GetFromJsonAsync<JsonElement>("/api/v1/relatorios/painel?de=2025-03-09&ate=2025-03-10");

            var faturamento = painel.GetProperty("faturamento");
            faturamento.GetProperty("total").GetDecimal().Should().Be(30.35m); //a despesa não entra
            faturamento.GetProperty("totalAnterior").GetDecimal().Should().Be(5.05m);
            faturamento.GetProperty("porDia").EnumerateArray().Select(d => (d.GetProperty("dia").GetString(), d.GetProperty("valor").GetDecimal()))
                .Should().Equal(("2025-03-09", 10.10m), ("2025-03-10", 20.25m));
            painel.GetProperty("anteriorDe").GetString().Should().Be("2025-03-07");
            painel.GetProperty("anteriorAte").GetString().Should().Be("2025-03-08");
        }

        [Fact]
        public async Task PedidosPorStatusEMaisVendidosSoComOsEntregues()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Painel Pedidos");
            var xTudo = await PedidosTests.CriarProdutoAsync(dono, "X-Tudo", 32.90m, controlaEstoque: false);
            var suco = await PedidosTests.CriarProdutoAsync(dono, "Suco", 8.50m, controlaEstoque: false);

            await EntregarAsync(dono, (xTudo, 2), (suco, 1)); //74,30
            await EntregarAsync(dono, (suco, 3));             //25,50
            var cancelado = await IdAsync(await PedidosTests.CriarPedidoAsync(dono, "Pedido", null, (xTudo, 10)));
            await dono.PatchAsync($"/api/v1/pedidos/cancelar/{cancelado}", null);
            await PedidosTests.CriarPedidoAsync(dono, "Pedido", null, (suco, 1)); //recebido
            await PedidosTests.CriarPedidoAsync(dono, "Orcamento", null, (xTudo, 5)); //orçamento não conta

            var hoje = HojeEmBrasilia.ToString("yyyy-MM-dd");
            var painel = await dono.GetFromJsonAsync<JsonElement>($"/api/v1/relatorios/painel?de={hoje}&ate={hoje}");

            var pedidos = painel.GetProperty("pedidos");
            pedidos.GetProperty("entregues").GetInt32().Should().Be(2);
            pedidos.GetProperty("porStatus").EnumerateArray().Select(s => (s.GetProperty("status").GetString(), s.GetProperty("quantidade").GetInt32()))
                .Should().Equal(("Recebido", 1), ("Entregue", 2), ("Cancelado", 1));
            pedidos.GetProperty("maisVendidos").EnumerateArray().Select(p => (p.GetProperty("nome").GetString(), p.GetProperty("quantidade").GetDecimal(), p.GetProperty("valor").GetDecimal()))
                .Should().Equal(("X-Tudo", 2m, 65.80m), ("Suco", 4m, 34.00m));
            painel.GetProperty("faturamento").GetProperty("total").GetDecimal().Should().Be(99.80m); //as receitas das duas entregas
        }

        [Fact]
        public async Task OcupacaoDividePelasHorasAbertasDeSegundaASabado()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Painel Agenda");
            var cliente = await CriarClienteAsync(dono, new { nome = "Aluno" });
            var professor = await IdAsync(await dono.PostAsJsonAsync("/api/v1/recursos", new { nome = "Prof. Ana", tipo = "Profissional" }));
            await dono.PostAsJsonAsync("/api/v1/recursos", new { nome = "Prof. Beto", tipo = "Profissional" }); //sem horários

            //A segunda-feira daqui a duas semanas: a semana inteira no futuro
            var hoje = HojeEmBrasilia;
            var segunda = hoje.AddDays(14 - ((int)hoje.DayOfWeek + 6) % 7);
            await MarcarAsync(dono, cliente, professor, segunda, 9, 90);
            await MarcarAsync(dono, cliente, professor, segunda.AddDays(2), 14, 180);
            var cancelado = await MarcarAsync(dono, cliente, professor, segunda.AddDays(3), 10, 60);
            await dono.PatchAsync($"/api/v1/agendamentos/cancelar/{cancelado}", null);

            var painel = await dono.GetFromJsonAsync<JsonElement>($"/api/v1/relatorios/painel?de={segunda:yyyy-MM-dd}&ate={segunda.AddDays(6):yyyy-MM-dd}");

            //6 dias abertos (domingo fecha) x 12 horas = 72 horas por professor
            var agenda = painel.GetProperty("agenda");
            agenda.GetProperty("horasMarcadas").GetDouble().Should().Be(4.5);
            agenda.GetProperty("horasAbertas").GetDouble().Should().Be(144);
            agenda.GetProperty("ocupacao").GetDouble().Should().Be(0.0313);
            agenda.GetProperty("porRecurso").EnumerateArray().Select(r => (r.GetProperty("nome").GetString(), r.GetProperty("ocupacao").GetDouble()))
                .Should().Equal(("Prof. Ana", 0.0625), ("Prof. Beto", 0));
        }

        [Fact]
        public async Task AtendenteNaoVeEModuloDesligadoTiraOBloco()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Painel Papeis");
            var (atendente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Atendente);
            var (gerente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Gerente);

            (await atendente.GetAsync("/api/v1/relatorios/painel")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await gerente.GetAsync("/api/v1/relatorios/painel")).StatusCode.Should().Be(HttpStatusCode.OK);

            (await dono.PutAsJsonAsync("/api/v1/modulos/agenda", new { ativo = false })).EnsureSuccessStatusCode();
            (await dono.PutAsJsonAsync("/api/v1/modulos/financeiro", new { ativo = false })).EnsureSuccessStatusCode();
            var painel = await dono.GetFromJsonAsync<JsonElement>("/api/v1/relatorios/painel");
            painel.GetProperty("agenda").ValueKind.Should().Be(JsonValueKind.Null);
            painel.GetProperty("faturamento").ValueKind.Should().Be(JsonValueKind.Null);
            painel.GetProperty("pedidos").ValueKind.Should().Be(JsonValueKind.Object);
            painel.GetProperty("faturamento").ValueKind.Should().Be(JsonValueKind.Null);

            (await dono.PutAsJsonAsync("/api/v1/modulos/relatorios", new { ativo = false })).EnsureSuccessStatusCode();
            (await dono.GetAsync("/api/v1/relatorios/painel")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task EmpresaBNaoVeOsNumerosDaAEPeriodoInvalidoDa400()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Painel A");
            await CriarClienteAsync(donoA, new { nome = "Cliente A1" });
            await CriarClienteAsync(donoA, new { nome = "Cliente A2" });
            await ReceitaPagaAsync(donoA, 500m);
            var donoB = await CriarEmpresaELogarAsync(api, "Painel B");

            var painelA = await donoA.GetFromJsonAsync<JsonElement>("/api/v1/relatorios/painel");
            painelA.GetProperty("clientes").GetProperty("novos").GetInt32().Should().Be(2);
            painelA.GetProperty("clientes").GetProperty("porDia").GetArrayLength().Should().Be(30);
            painelA.GetProperty("faturamento").GetProperty("total").GetDecimal().Should().Be(500m);

            var painelB = await donoB.GetFromJsonAsync<JsonElement>("/api/v1/relatorios/painel");
            painelB.GetProperty("clientes").GetProperty("novos").GetInt32().Should().Be(0);
            painelB.GetProperty("faturamento").GetProperty("total").GetDecimal().Should().Be(0);

            (await donoA.GetAsync("/api/v1/relatorios/painel?de=2026-02-01&ate=2026-01-01")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var longo = await donoA.GetAsync("/api/v1/relatorios/painel?de=2024-01-01&ate=2025-12-31");
            longo.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await longo.Content.ReadAsStringAsync()).Should().Contain("no máximo 366 dias");
        }

        [Fact]
        public async Task SegundaChamadaVemDoCacheMasSoDaPropriaEmpresa()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Painel Cache A");
            await CriarClienteAsync(donoA, new { nome = "Primeiro cliente" });
            var donoB = await CriarEmpresaELogarAsync(api, "Painel Cache B");

            var primeira = await donoA.GetFromJsonAsync<JsonElement>("/api/v1/relatorios/painel");
            var deB = await donoB.GetFromJsonAsync<JsonElement>("/api/v1/relatorios/painel"); //mesmo período, logo depois
            await CriarClienteAsync(donoA, new { nome = "Segundo cliente" });
            var segunda = await donoA.GetFromJsonAsync<JsonElement>("/api/v1/relatorios/painel");

            //A segunda chamada da A veio do cache: mesmo horário de cálculo, e o cliente novo ainda não aparece
            segunda.GetProperty("calculadoEm").GetString().Should().Be(primeira.GetProperty("calculadoEm").GetString());
            segunda.GetProperty("clientes").GetProperty("novos").GetInt32().Should().Be(1);

            //A B, com o mesmo período, recebeu o painel dela, e não o guardado da A
            deB.GetProperty("clientes").GetProperty("novos").GetInt32().Should().Be(0);

            //Outro período é outra chave: calcula de novo e já vê os dois clientes
            var hoje = HojeEmBrasilia.ToString("yyyy-MM-dd");
            (await donoA.GetFromJsonAsync<JsonElement>($"/api/v1/relatorios/painel?de={hoje}&ate={hoje}"))
                .GetProperty("clientes").GetProperty("novos").GetInt32().Should().Be(2);
        }

        [Fact]
        public async Task CsvDeLancamentosEPedidosComVirgulaDataDeBrasiliaESoDaPropriaEmpresa()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Painel Csv");
            var cliente = await CriarClienteAsync(dono, new { nome = "Silva; Souza" });
            var receita = await IdAsync(await dono.PostAsJsonAsync("/api/v1/lancamentos",
                new { tipo = "Receita", descricao = "Aula \"extra\"", categoria = "Aulas", valor = 1234.5m, vencimento = "2025-03-09", clienteId = cliente }));
            await dono.PatchAsync($"/api/v1/lancamentos/pagar/{receita}", null);
            await PagoEmAsync(receita, new DateTime(2025, 3, 10, 2, 30, 0, DateTimeKind.Utc)); //23:30 do dia 9 em Brasília
            var xTudo = await PedidosTests.CriarProdutoAsync(dono, "X-Tudo", 32.90m, controlaEstoque: false);
            await PedidosTests.CriarPedidoAsync(dono, "Pedido", cliente, (xTudo, 2.5m));
            var outra = await CriarEmpresaELogarAsync(api, "Painel Csv Outra");

            var lancamentos = await dono.GetAsync("/api/v1/relatorios/lancamentos.csv?de=2025-03-01&ate=2025-03-31");
            lancamentos.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
            lancamentos.Content.Headers.ContentDisposition!.FileName.Should().Contain("lancamentos-2025-03-01-a-2025-03-31.csv");
            (await TextoAsync(lancamentos)).Should().Be(
                "Vencimento;Tipo;Descrição;Categoria;Cliente;Valor;Situação;Pago em\r\n" +
                "09/03/2025;Receita;\"Aula \"\"extra\"\"\";Aulas;\"Silva; Souza\";1234,50;Pago;09/03/2025 23:30\r\n");

            var hoje = HojeEmBrasilia.ToString("yyyy-MM-dd");
            var pedidos = await TextoAsync(await dono.GetAsync($"/api/v1/relatorios/pedidos.csv?de={hoje}&ate={hoje}"));
            pedidos.Split("\r\n")[0].Should().Be("Data;Tipo;Status;Cliente;Itens;Total;Observações");
            pedidos.Split("\r\n")[1].Should().EndWith(";Pedido;Recebido;\"Silva; Souza\";2,5x X-Tudo;82,25;");

            //A outra empresa, no mesmo período, recebe só o cabeçalho
            (await TextoAsync(await outra.GetAsync("/api/v1/relatorios/lancamentos.csv?de=2025-03-01&ate=2025-03-31")))
                .Should().Be("Vencimento;Tipo;Descrição;Categoria;Cliente;Valor;Situação;Pago em\r\n");

            //Sem o Financeiro, não há CSV de lançamentos; o de pedidos continua
            (await dono.PutAsJsonAsync("/api/v1/modulos/financeiro", new { ativo = false })).EnsureSuccessStatusCode();
            (await dono.GetAsync("/api/v1/relatorios/lancamentos.csv")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await dono.GetAsync("/api/v1/relatorios/pedidos.csv")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        #region Auxiliares

        //Tira o BOM do começo, que o teste do Csv já confere
        private static async Task<string> TextoAsync(HttpResponseMessage resposta)
        {
            resposta.EnsureSuccessStatusCode();
            return System.Text.Encoding.UTF8.GetString((await resposta.Content.ReadAsByteArrayAsync())[3..]);
        }

        private static async Task<Guid> IdAsync(HttpResponseMessage resposta)
        {
            resposta.EnsureSuccessStatusCode();
            return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        private static async Task<Guid> ReceitaPagaAsync(HttpClient http, decimal valor)
        {
            var id = await IdAsync(await http.PostAsJsonAsync("/api/v1/lancamentos",
                new { tipo = "Receita", descricao = "Venda", categoria = "Venda", valor, vencimento = "2025-03-09" }));
            (await http.PatchAsync($"/api/v1/lancamentos/pagar/{id}", null)).EnsureSuccessStatusCode();
            return id;
        }

        //A baixa grava "agora"; o teste muda o instante direto no banco para cair num dia conhecido
        private async Task PagoEmAsync(Guid lancamentoId, DateTime pagoEm)
        {
            using var scope = api.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<DataContext>().Set<Lancamento>().IgnoreQueryFilters()
                .Where(l => l.Id == lancamentoId)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.PagoEm, pagoEm));
        }

        private static async Task EntregarAsync(HttpClient http, params (Guid produtoId, decimal quantidade)[] itens)
        {
            var id = await IdAsync(await PedidosTests.CriarPedidoAsync(http, "Pedido", null, itens));
            for (var i = 0; i < 3; i++) (await http.PatchAsync($"/api/v1/pedidos/avancar/{id}", null)).EnsureSuccessStatusCode();
        }

        private static async Task<Guid> MarcarAsync(HttpClient http, Guid clienteId, Guid recursoId, DateOnly dia, int hora, int minutos)
        {
            var inicio = new DateTimeOffset(dia.ToDateTime(new TimeOnly(hora, 0)), TimeSpan.FromHours(-3));
            return await IdAsync(await http.PostAsJsonAsync("/api/v1/agendamentos",
                new { clienteId, recursoId, inicio, fim = inicio.AddMinutes(minutos), observacoes = (string?)null }));
        }

        #endregion
    }
}
