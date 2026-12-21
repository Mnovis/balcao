using Api.Balcao.Domain.Entities;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    [Collection("Api")]
    public class AgendamentosTests(ApiFixture api)
    {
        //Daqui a dois dias, às 14h de Brasília: sempre no futuro e com hora redonda
        private static readonly DateTimeOffset Amanha14h =
            new(DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(2).AddHours(14), DateTimeKind.Unspecified), TimeSpan.FromHours(-3));

        [Fact]
        public async Task HorarioQueEncostaPassaEHorarioQueInvadeERecusado()
        {
            var (empresa, clienteId, recursoId) = await AgendaAsync("Anilha Encosta");

            (await MarcarAsync(empresa, clienteId, recursoId, Amanha14h, Amanha14h.AddHours(1))).StatusCode.Should().Be(HttpStatusCode.Created);

            //15h às 16h começa quando o outro termina: não bate
            (await MarcarAsync(empresa, clienteId, recursoId, Amanha14h.AddHours(1), Amanha14h.AddHours(2))).StatusCode.Should().Be(HttpStatusCode.Created);

            //14h30 às 15h30 invade os dois
            var invade = await MarcarAsync(empresa, clienteId, recursoId, Amanha14h.AddMinutes(30), Amanha14h.AddMinutes(90));
            invade.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await invade.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()
                .Should().Be($"Prof. Teste já tem horário das 14:00 às 15:00 de {Amanha14h:dd/MM}.");

            //Outro recurso no mesmo horário: livre
            var outroRecurso = await RecursoAsync(empresa, "Sala 2");
            (await MarcarAsync(empresa, clienteId, outroRecurso, Amanha14h.AddMinutes(30), Amanha14h.AddMinutes(90))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Fact]
        public async Task CancelarLiberaOHorarioEStatusFinalNaoMuda()
        {
            var (empresa, clienteId, recursoId) = await AgendaAsync("Anilha Cancelar");

            var id = await IdAsync(await MarcarAsync(empresa, clienteId, recursoId, Amanha14h, Amanha14h.AddHours(1)));
            var cancelado = await empresa.PatchAsync($"/api/v1/agendamentos/cancelar/{id}", null);
            (await cancelado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString().Should().Be("Cancelado");

            (await MarcarAsync(empresa, clienteId, recursoId, Amanha14h, Amanha14h.AddHours(1))).StatusCode.Should().Be(HttpStatusCode.Created);

            (await empresa.PatchAsync($"/api/v1/agendamentos/cancelar/{id}", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await empresa.PatchAsync($"/api/v1/agendamentos/concluir/{id}", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task RemarcarNaoBateComOProprioHorarioMasBateComOsOutros()
        {
            var (empresa, clienteId, recursoId) = await AgendaAsync("Anilha Remarcar");

            var id = await IdAsync(await MarcarAsync(empresa, clienteId, recursoId, Amanha14h, Amanha14h.AddHours(1)));
            await MarcarAsync(empresa, clienteId, recursoId, Amanha14h.AddHours(3), Amanha14h.AddHours(4));

            //Esticar o próprio horário em 30 minutos: só bate com ele mesmo, então passa
            var esticado = await empresa.PutAsJsonAsync($"/api/v1/agendamentos/{id}",
                Corpo(clienteId, recursoId, Amanha14h, Amanha14h.AddMinutes(90), "Avaliação física"));
            esticado.StatusCode.Should().Be(HttpStatusCode.OK);
            var corpo = await esticado.Content.ReadFromJsonAsync<JsonElement>();
            corpo.GetProperty("fim").GetDateTime().Should().Be(Amanha14h.AddMinutes(90).UtcDateTime);
            corpo.GetProperty("observacoes").GetString().Should().Be("Avaliação física");
            corpo.GetProperty("clienteNome").GetString().Should().Be("Aluno Teste");

            (await empresa.PutAsJsonAsync($"/api/v1/agendamentos/{id}", Corpo(clienteId, recursoId, Amanha14h.AddHours(3), Amanha14h.AddHours(4), null)))
                .StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task DezMarcacoesIguaisAoMesmoTempoSoUmaPassa()
        {
            var (empresa, clienteId, recursoId) = await AgendaAsync("Anilha Simultaneas");

            var respostas = await Task.WhenAll(Enumerable.Range(0, 10)
                .Select(_ => MarcarAsync(empresa, clienteId, recursoId, Amanha14h, Amanha14h.AddHours(1))));

            respostas.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
            respostas.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(9);

            var semana = await empresa.GetFromJsonAsync<List<JsonElement>>(Periodo(Amanha14h.AddDays(-1), Amanha14h.AddDays(6)));
            semana.Should().ContainSingle();
        }

        [Fact]
        public async Task RegrasDoHorarioERecursoDesativado()
        {
            var (empresa, clienteId, recursoId) = await AgendaAsync("Anilha Regras");

            (await MarcarAsync(empresa, clienteId, recursoId, Amanha14h.AddDays(-5), Amanha14h.AddDays(-5).AddHours(1)))
                .StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await MarcarAsync(empresa, clienteId, recursoId, Amanha14h, Amanha14h.AddMinutes(-30)))
                .StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await MarcarAsync(empresa, Guid.NewGuid(), recursoId, Amanha14h, Amanha14h.AddHours(1)))
                .StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await empresa.PatchAsync($"/api/v1/recursos/desativar/{recursoId}", null)).EnsureSuccessStatusCode();
            var desativado = await MarcarAsync(empresa, clienteId, recursoId, Amanha14h, Amanha14h.AddHours(1));
            desativado.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await desativado.Content.ReadFromJsonAsync<List<string>>()).Should().Equal("O recurso Prof. Teste está desativado.");

            (await empresa.GetAsync(Periodo(Amanha14h, Amanha14h.AddDays(43)))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await empresa.GetAsync(Periodo(Amanha14h, Amanha14h))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task AtendenteMarcaEClienteComHorarioNaoEExcluido()
        {
            var (dono, clienteId, recursoId) = await AgendaAsync("Anilha Atendente");
            var (atendente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Atendente);

            (await MarcarAsync(atendente, clienteId, recursoId, Amanha14h, Amanha14h.AddHours(1))).StatusCode.Should().Be(HttpStatusCode.Created);

            var excluir = await dono.DeleteAsync($"/api/v1/clientes/{clienteId}");
            excluir.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task EmpresaANaoVeRemarcaNemCancelaHorariosDaBNemUsaRecursoDela()
        {
            var (empresaA, clienteA, _) = await AgendaAsync("Anilha Isolamento A");
            var (empresaB, clienteB, recursoB) = await AgendaAsync("Chave Isolamento B");

            var idB = await IdAsync(await MarcarAsync(empresaB, clienteB, recursoB, Amanha14h, Amanha14h.AddHours(1)));

            (await empresaA.GetFromJsonAsync<List<JsonElement>>(Periodo(Amanha14h.AddDays(-1), Amanha14h.AddDays(1)))).Should().BeEmpty();
            (await empresaA.GetAsync($"/api/v1/agendamentos/{idB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.PutAsJsonAsync($"/api/v1/agendamentos/{idB}", Corpo(clienteB, recursoB, Amanha14h.AddHours(5), Amanha14h.AddHours(6), null)))
                .StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.PatchAsync($"/api/v1/agendamentos/cancelar/{idB}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);

            //Recurso da B com cliente da A: para a A, o recurso não existe
            (await MarcarAsync(empresaA, clienteA, recursoB, Amanha14h.AddHours(3), Amanha14h.AddHours(4))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var intacto = await empresaB.GetFromJsonAsync<JsonElement>($"/api/v1/agendamentos/{idB}");
            intacto.GetProperty("status").GetString().Should().Be("Marcado");
            intacto.GetProperty("inicio").GetDateTime().Should().Be(Amanha14h.UtcDateTime);
        }

        #region Auxiliares

        private async Task<(HttpClient Empresa, Guid ClienteId, Guid RecursoId)> AgendaAsync(string nomeEmpresa)
        {
            var empresa = await CriarEmpresaELogarAsync(api, nomeEmpresa);

            var cliente = await empresa.PostAsJsonAsync("/api/v1/clientes", new { nome = "Aluno Teste", telefone = "(21) 99999-0000" });
            cliente.EnsureSuccessStatusCode();

            return (empresa, await IdAsync(cliente), await RecursoAsync(empresa, "Prof. Teste"));
        }

        private static async Task<Guid> RecursoAsync(HttpClient empresa, string nome)
        {
            var resposta = await empresa.PostAsJsonAsync("/api/v1/recursos", new { nome, tipo = "Profissional" });
            resposta.EnsureSuccessStatusCode();
            return await IdAsync(resposta);
        }

        private static object Corpo(Guid clienteId, Guid recursoId, DateTimeOffset inicio, DateTimeOffset fim, string? observacoes) =>
            new { clienteId, recursoId, inicio, fim, observacoes };

        private static Task<HttpResponseMessage> MarcarAsync(HttpClient empresa, Guid clienteId, Guid recursoId, DateTimeOffset inicio, DateTimeOffset fim) =>
            empresa.PostAsJsonAsync("/api/v1/agendamentos", Corpo(clienteId, recursoId, inicio, fim, null));

        private static string Periodo(DateTimeOffset de, DateTimeOffset ate) =>
            $"/api/v1/agendamentos?de={Uri.EscapeDataString(de.ToString("O"))}&ate={Uri.EscapeDataString(ate.ToString("O"))}";

        private static async Task<Guid> IdAsync(HttpResponseMessage resposta) =>
            (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        #endregion
    }
}
