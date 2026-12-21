using Api.Balcao.Application.Interfaces;
using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// A mensalidade gera um lançamento por mês, nunca dois, e só na empresa dela.
    /// </summary>
    [Collection("Api")]
    public class MensalidadesTests(ApiFixture api)
    {
        private static DateOnly HojeEmBrasilia =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Sao_Paulo"));

        [Fact]
        public async Task CadastrarGeraOMesAtualOuOProximoSeODiaJaPassou()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Anilha Cadastro");
            var aluno = await CriarClienteAsync(dono, new { nome = "Aluno Cadastro" });

            foreach (var dia in new[] { 1, 28 })
            {
                await CriarMensalidadeAsync(dono, aluno, $"Plano dia {dia}", 129.90m, dia);

                var hoje = HojeEmBrasilia;
                var esperado = new DateOnly(hoje.Year, hoje.Month, dia);
                if (esperado < hoje) esperado = esperado.AddMonths(1);

                var doMes = await dono.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={esperado:yyyy-MM}");
                var lancamento = doMes.Should().ContainSingle(l => l.GetProperty("descricao").GetString()!.StartsWith($"Plano dia {dia}")).Subject;
                lancamento.GetProperty("vencimento").GetString().Should().Be(esperado.ToString("yyyy-MM-dd"));
                lancamento.GetProperty("categoria").GetString().Should().Be("Mensalidade");
                lancamento.GetProperty("valor").GetDecimal().Should().Be(129.90m);
                lancamento.GetProperty("clienteNome").GetString().Should().Be("Aluno Cadastro");
            }
        }

        [Fact]
        public async Task GerarDuasVezesNaoDuplicaNemGeraDesativadaNemDeOutraEmpresa()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Anilha Gerar A");
            var ativa = await CriarMensalidadeAsync(donoA, await CriarClienteAsync(donoA, new { nome = "Aluna Ativa" }), "Plano ativo", 99m, 10);
            var desativada = await CriarMensalidadeAsync(donoA, await CriarClienteAsync(donoA, new { nome = "Aluna Saiu" }), "Plano parado", 99m, 10);
            (await donoA.PatchAsync($"/api/v1/mensalidades/desativar/{desativada}", null)).EnsureSuccessStatusCode();

            var donoB = await CriarEmpresaELogarAsync(api, "Anilha Gerar B");
            await CriarMensalidadeAsync(donoB, await CriarClienteAsync(donoB, new { nome = "Aluno da B" }), "Plano da B", 80m, 10);

            //Um mês lá na frente: só a tarefa gera ele
            var mesFuturo = HojeEmBrasilia.AddMonths(3);
            var empresaA = Guid.Parse(ClaimDoToken(donoA, "tenantId"));
            await GerarDoMesAsync(empresaA, mesFuturo);
            await GerarDoMesAsync(empresaA, mesFuturo);

            var doMesA = await donoA.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={mesFuturo:yyyy-MM}");
            doMesA.Should().ContainSingle().Which.GetProperty("descricao").GetString().Should().Be($"Plano ativo ({mesFuturo:MM/yyyy})");
            (await donoB.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={mesFuturo:yyyy-MM}")).Should().BeEmpty();

            //A tarefa da manhã inteira, duas vezes: o mês atual e o próximo continuam com um lançamento cada
            var antes = await LancamentosDaMensalidadeAsync(donoA, ativa);
            await RodarRotinaAsync();
            await RodarRotinaAsync();
            (await LancamentosDaMensalidadeAsync(donoA, ativa)).Should().Be(antes);
        }

        [Fact]
        public async Task AtendenteSoConsultaEEmpresaANaoMexeNasMensalidadesDaB()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Anilha Papel A");
            var (atendente, _) = await CriarFuncionarioELogarAsync(api, donoA, Perfil.Atendente);
            var alunoA = await CriarClienteAsync(donoA, new { nome = "Aluno A" });
            var idA = await CriarMensalidadeAsync(donoA, alunoA, "Plano A", 100m, 5);

            (await atendente.GetFromJsonAsync<List<JsonElement>>("/api/v1/mensalidades")).Should().ContainSingle();
            (await atendente.PostAsJsonAsync("/api/v1/mensalidades", Corpo(alunoA, "Outro", 1m, 5))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

            var donoB = await CriarEmpresaELogarAsync(api, "Anilha Papel B");
            (await donoB.GetFromJsonAsync<List<JsonElement>>("/api/v1/mensalidades")).Should().BeEmpty();
            (await donoB.GetAsync($"/api/v1/mensalidades/{idA}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await donoB.PatchAsync($"/api/v1/mensalidades/desativar/{idA}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await donoB.PostAsJsonAsync("/api/v1/mensalidades", Corpo(alunoA, "Plano com aluno da A", 50m, 5)))
                .StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var invalida = await donoA.PostAsJsonAsync("/api/v1/mensalidades", Corpo(alunoA, "Plano", 50m, 31));
            invalida.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await invalida.Content.ReadAsStringAsync()).Should().Contain("de 1 a 28");
        }

        [Fact]
        public async Task VencidaAvisaOClienteUmaVezSoEPagaNoPrazoOuSemEmailNao()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Anilha Vencidas");
            var atrasada = await CriarClienteAsync(dono, new { nome = "Aluna Atrasada", email = "atrasada@anilha-vencidas.test" });
            var pagou = await CriarClienteAsync(dono, new { nome = "Aluna Pagou", email = "pagou@anilha-vencidas.test" });
            var noPrazo = await CriarClienteAsync(dono, new { nome = "Aluna No Prazo", email = "prazo@anilha-vencidas.test" });
            var semEmail = await CriarClienteAsync(dono, new { nome = "Aluno Sem Email" });

            var vencidas = new List<Guid>();
            foreach (var cliente in new[] { atrasada, pagou, semEmail })
            {
                vencidas.Add(await CriarMensalidadeAsync(dono, cliente, "Plano mensal", 99.90m, 10));
            }
            await CriarMensalidadeAsync(dono, noPrazo, "Plano mensal", 99.90m, 10);

            //O cadastro gera meses futuros: aqui o vencimento de três delas vai para 5 dias atrás, e uma é paga
            using (var scope = api.Services.CreateScope())
            {
                var lancamentos = scope.ServiceProvider.GetRequiredService<DataContext>().Set<Lancamento>().IgnoreQueryFilters();
                await lancamentos.Where(l => vencidas.Contains(l.MensalidadeId!.Value))
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.Vencimento, HojeEmBrasilia.AddDays(-5)));
                await lancamentos.Where(l => l.ClienteId == pagou)
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.PagoEm, DateTime.UtcNow));
            }

            var caixa = new CaixaDeEmailFalsa();
            await RodarRotinaAsync(caixa);
            await RodarRotinaAsync(caixa);

            var avisos = caixa.Para("atrasada@anilha-vencidas.test");
            avisos.Should().ContainSingle();
            avisos[0].Assunto.Should().Be($"Sua mensalidade na Anilha Vencidas venceu em {HojeEmBrasilia.AddDays(-5):dd/MM}");
            caixa.Para("pagou@anilha-vencidas.test").Should().BeEmpty();
            caixa.Para("prazo@anilha-vencidas.test").Should().BeEmpty();

            //Na tela, a vencida aparece como Vencido
            var doMes = await dono.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={HojeEmBrasilia.AddDays(-5):yyyy-MM}&situacao=Vencido");
            doMes.Select(l => l.GetProperty("clienteNome").GetString()).Should().BeEquivalentTo("Aluna Atrasada", "Aluno Sem Email");
        }

        #region Auxiliares

        private static object Corpo(Guid clienteId, string descricao, decimal valor, int diaVencimento) =>
            new { clienteId, descricao, valor, diaVencimento };

        private static async Task<Guid> CriarMensalidadeAsync(HttpClient http, Guid clienteId, string descricao, decimal valor, int dia)
        {
            var resposta = await http.PostAsJsonAsync("/api/v1/mensalidades", Corpo(clienteId, descricao, valor, dia));
            resposta.StatusCode.Should().Be(HttpStatusCode.Created);
            return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        //Do mês atual até o próximo: onde o cadastro e a tarefa de hoje podem ter gerado algo
        private static async Task<int> LancamentosDaMensalidadeAsync(HttpClient http, Guid mensalidadeId)
        {
            var hoje = HojeEmBrasilia;
            var total = 0;
            foreach (var mes in new[] { hoje, hoje.AddMonths(1) })
            {
                var lista = await http.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={mes:yyyy-MM}");
                total += lista!.Count(l => l.GetProperty("descricao").GetString()!.StartsWith("Plano ativo"));
            }
            return total;
        }

        private ServiceProvider ServicosDasTarefas(CaixaDeEmailFalsa? caixa = null) =>
            new ServiceCollection()
                .AdicionarServicosDasTarefas(api.ConnectionString)
                .AddSingleton<IEmailService>(caixa ?? new CaixaDeEmailFalsa())
                .AddSingleton<IBackgroundJobClient, FilaNaHora>()
                .BuildServiceProvider();

        private async Task GerarDoMesAsync(Guid empresaId, DateOnly dia)
        {
            await using var provider = ServicosDasTarefas();
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<IEscolherEmpresa>().Escolher(empresaId);
            await scope.ServiceProvider.GetRequiredService<IMensalidadeService>().GerarMensalidadesDoMes(dia);
        }

        private async Task RodarRotinaAsync(CaixaDeEmailFalsa? caixa = null)
        {
            await using var provider = ServicosDasTarefas(caixa);
            using var scope = provider.CreateScope();
            await ActivatorUtilities.CreateInstance<RotinaDoFinanceiroTarefa>(scope.ServiceProvider).ExecutarAsync();
        }

        #endregion
    }
}
