using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// O lembrete é uma tarefa agendada para 24 horas antes. A fila dos testes guarda a tarefa,
    /// e cada teste roda quando quer, sem esperar o relógio.
    /// </summary>
    [Collection("Api")]
    public class LembreteTests(ApiFixture api)
    {
        //Daqui a três dias, às 9h de Brasília
        private static readonly DateTimeOffset Inicio =
            new(DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(3).AddHours(9), DateTimeKind.Unspecified), TimeSpan.FromHours(-3));

        [Fact]
        public async Task AgendaParaVinteEQuatroHorasAntesEMandaUmaVezSo()
        {
            var (empresa, clienteId, recursoId) = await AgendaAsync("Anilha Lembrete", "aluna.lembrete@exemplo.test");

            var id = await MarcarAsync(empresa, clienteId, recursoId, Inicio);

            var tarefa = api.Fila.Agendadas(id).Should().ContainSingle().Subject;
            tarefa.Quando.Should().Be(Inicio.UtcDateTime.AddHours(-24));

            api.Fila.Rodar(tarefa.Job);
            api.Fila.Rodar(tarefa.Job); //rodou de novo depois de uma falha: não manda outra vez

            var email = api.Emails.Para("aluna.lembrete@exemplo.test").Should().ContainSingle().Subject;
            email.Assunto.Should().Be($"Lembrete: seu horário na Anilha Lembrete em {Inicio:dd/MM} às 09:00");
            email.Texto.Should().Contain("Prof. Lembrete").And.Contain("das 09:00 às 10:00");
        }

        [Fact]
        public async Task CanceladoNaoRecebeERemarcadoSoRecebeODoHorarioNovo()
        {
            var (empresa, clienteId, recursoId) = await AgendaAsync("Anilha Remarcado", "aluno.remarcado@exemplo.test");

            var cancelado = await MarcarAsync(empresa, clienteId, recursoId, Inicio);
            (await empresa.PatchAsync($"/api/v1/agendamentos/cancelar/{cancelado}", null)).EnsureSuccessStatusCode();
            api.Fila.Rodar(api.Fila.Agendadas(cancelado).Single().Job);

            var remarcado = await MarcarAsync(empresa, clienteId, recursoId, Inicio.AddHours(2));
            (await empresa.PutAsJsonAsync($"/api/v1/agendamentos/{remarcado}",
                new { clienteId, recursoId, inicio = Inicio.AddHours(4), fim = Inicio.AddHours(5) })).EnsureSuccessStatusCode();

            var tarefas = api.Fila.Agendadas(remarcado);
            tarefas.Should().HaveCount(2);
            tarefas.ForEach(t => api.Fila.Rodar(t.Job));

            api.Emails.Para("aluno.remarcado@exemplo.test").Should().ContainSingle()
                .Which.Texto.Should().Contain("das 13:00 às 14:00");
        }

        [Fact]
        public async Task SemLembreteParaQuemMarcaEmCimaDaHoraOuNaoTemEmail()
        {
            var (empresa, clienteId, recursoId) = await AgendaAsync("Anilha Sem Lembrete", null);

            var emCimaDaHora = await MarcarAsync(empresa, clienteId, recursoId, DateTimeOffset.UtcNow.AddHours(3));
            api.Fila.Agendadas(emCimaDaHora).Should().BeEmpty();

            var semEmail = await MarcarAsync(empresa, clienteId, recursoId, Inicio);
            api.Fila.Rodar(api.Fila.Agendadas(semEmail).Single().Job);

            var horario = await empresa.GetFromJsonAsync<JsonElement>($"/api/v1/agendamentos/{semEmail}");
            horario.GetProperty("status").GetString().Should().Be("Marcado");
        }

        #region Auxiliares

        private async Task<(HttpClient Empresa, Guid ClienteId, Guid RecursoId)> AgendaAsync(string nomeEmpresa, string? emailDoCliente)
        {
            var empresa = await CriarEmpresaELogarAsync(api, nomeEmpresa);

            var cliente = await empresa.PostAsJsonAsync("/api/v1/clientes", new { nome = "Aluno Lembrete", email = emailDoCliente });
            var recurso = await empresa.PostAsJsonAsync("/api/v1/recursos", new { nome = "Prof. Lembrete", tipo = "Profissional" });

            return (empresa, await IdAsync(cliente), await IdAsync(recurso));
        }

        private static async Task<Guid> MarcarAsync(HttpClient empresa, Guid clienteId, Guid recursoId, DateTimeOffset inicio)
        {
            var resposta = await empresa.PostAsJsonAsync("/api/v1/agendamentos", new { clienteId, recursoId, inicio, fim = inicio.AddHours(1) });
            resposta.StatusCode.Should().Be(HttpStatusCode.Created);
            return await IdAsync(resposta);
        }

        private static async Task<Guid> IdAsync(HttpResponseMessage resposta)
        {
            resposta.EnsureSuccessStatusCode();
            return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        #endregion
    }
}
