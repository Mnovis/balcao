using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Infrastructure.Contexts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Convite por e-mail: link de uso único, com prazo, que cria a conta ou liga uma conta existente
    /// à empresa. E a equipe: quem convida, quem vê e quem remove quem.
    /// </summary>
    [Collection("Api")]
    public class ConvitesTests(ApiFixture api)
    {
        [Fact]
        public async Task DonoConvidaAtendenteQueCriaAContaEEntra()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Convites");
            var email = NovoEmail();

            var convidar = await dono.PostAsJsonAsync("/api/v1/convites", new { email, perfil = "Atendente" });
            convidar.StatusCode.Should().Be(HttpStatusCode.Created);

            //O e-mail saiu pela fila, com o nome da empresa e o link
            var emails = api.Emails.Para(email);
            emails.Should().ContainSingle();
            emails[0].Assunto.Should().Contain("Tijolo Convites");
            var token = api.Emails.TokenDoLink(email, "convite");

            //A página do link mostra a empresa e o papel, sem login
            var convite = await api.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/convites/{token}");
            convite.GetProperty("empresa").GetString().Should().Be("Tijolo Convites");
            convite.GetProperty("perfil").GetString().Should().Be("Atendente");
            convite.GetProperty("contaExistente").GetBoolean().Should().BeFalse();

            //Aceitar cria a conta e já devolve o token da empresa
            var aceite = await AceitarAsync(token, new { nome = "Paula Atendente", senha = Senha });
            aceite.StatusCode.Should().Be(HttpStatusCode.OK);
            var acesso = await aceite.Content.ReadFromJsonAsync<JsonElement>();
            acesso.GetProperty("perfil").GetString().Should().Be("Atendente");
            acesso.GetProperty("empresa").GetString().Should().Be("Tijolo Convites");
            (await LogarAsync(api, email, Senha)).Should().NotBeNull();

            //Na equipe: o dono e a atendente, sem convite pendente
            var equipe = await dono.GetFromJsonAsync<JsonElement>("/api/v1/equipe");
            equipe.GetProperty("membros").EnumerateArray().Select(m => m.GetProperty("perfil").GetString())
                .Should().Equal("Dono", "Atendente");
            equipe.GetProperty("convites").GetArrayLength().Should().Be(0);

            //O mesmo link não serve duas vezes
            (await AceitarAsync(token, new { nome = "Outra Pessoa", senha = Senha })).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await api.CreateClient().GetAsync($"/api/v1/convites/{token}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task QuemJaTemContaConfirmaComASenhaDela()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Empresa A Convite Conta");
            var donoB = await CriarEmpresaELogarAsync(api, "Empresa B Convite Conta");
            var emailDoDonoB = ClaimDoToken(donoB, "email");

            (await donoA.PostAsJsonAsync("/api/v1/convites", new { email = emailDoDonoB, perfil = "gerente" })).EnsureSuccessStatusCode();
            var token = api.Emails.TokenDoLink(emailDoDonoB, "convite");

            (await api.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/convites/{token}"))
                .GetProperty("contaExistente").GetBoolean().Should().BeTrue();

            (await AceitarAsync(token, new { senha = "Errada@123" })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

            var aceite = await AceitarAsync(token, new { senha = Senha });
            aceite.StatusCode.Should().Be(HttpStatusCode.OK);
            (await aceite.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("perfil").GetString().Should().Be("Gerente");

            //Agora a pessoa tem duas empresas: o login pede a escolha
            var login = await api.CreateClient().PostAsJsonAsync("/api/v1/usuarios/autenticar", new { email = emailDoDonoB, senha = Senha });
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("empresas").GetArrayLength().Should().Be(2);
        }

        [Fact]
        public async Task ConviteCanceladoVencidoOuSubstituidoNaoServe()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Convites Vencidos");

            //Cancelado
            var cancelado = NovoEmail();
            var id = await ConvidarAsync(dono, cancelado);
            var tokenCancelado = api.Emails.TokenDoLink(cancelado, "convite");
            (await dono.PatchAsync($"/api/v1/convites/cancelar/{id}", null)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await dono.PatchAsync($"/api/v1/convites/cancelar/{id}", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await AceitarAsync(tokenCancelado, new { nome = "Fulano", senha = Senha })).StatusCode.Should().Be(HttpStatusCode.NotFound);

            //Vencido
            var vencido = NovoEmail();
            var idVencido = await ConvidarAsync(dono, vencido);
            using (var scope = api.Services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<DataContext>().Set<Convite>().IgnoreQueryFilters()
                    .Where(c => c.Id == idVencido)
                    .ExecuteUpdateAsync(c => c.SetProperty(x => x.ExpiraEm, DateTime.UtcNow.AddMinutes(-1)));
            }
            var tokenVencido = api.Emails.TokenDoLink(vencido, "convite");
            (await api.CreateClient().GetAsync($"/api/v1/convites/{tokenVencido}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await AceitarAsync(tokenVencido, new { nome = "Fulano", senha = Senha })).StatusCode.Should().Be(HttpStatusCode.NotFound);

            //Substituído: o convite novo para o mesmo email cancela o anterior
            var repetido = NovoEmail();
            await ConvidarAsync(dono, repetido);
            var primeiroToken = api.Emails.TokenDoLink(repetido, "convite");
            await ConvidarAsync(dono, repetido);
            (await api.CreateClient().GetAsync($"/api/v1/convites/{primeiroToken}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await api.CreateClient().GetAsync($"/api/v1/convites/{api.Emails.TokenDoLink(repetido, "convite")}")).StatusCode.Should().Be(HttpStatusCode.OK);

            //Token inventado
            (await api.CreateClient().GetAsync("/api/v1/convites/token-que-nao-existe")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task DoisAceitesAoMesmoTempoSoUmPassa()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Aceites Simultâneos");
            var email = NovoEmail();
            await ConvidarAsync(dono, email);
            var token = api.Emails.TokenDoLink(email, "convite");

            var respostas = await Task.WhenAll(
                AceitarAsync(token, new { nome = "Primeira Aba", senha = Senha }),
                AceitarAsync(token, new { nome = "Segunda Aba", senha = Senha }));

            respostas.Select(r => r.StatusCode).Should().BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.NotFound]);
        }

        [Fact]
        public async Task EmailSaiUmaVezSoMesmoSeATarefaRodarDeNovo()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo E-mail Repetido");
            var email = NovoEmail();
            var id = await ConvidarAsync(dono, email);

            //Simula o worker rodando a mesma tarefa outra vez depois de uma falha
            using (var scope = api.Services.CreateScope())
            {
                await ActivatorUtilities.CreateInstance<EnviarConviteTarefa>(scope.ServiceProvider)
                    .ExecutarAsync(id, "http://localhost:3000/convite/qualquer");
            }

            api.Emails.Para(email).Should().ContainSingle();
        }

        [Fact]
        public async Task AtendenteNaoMexeNaEquipeEGerenteSoRemoveAtendente()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Equipe Papéis");
            var donoId = Guid.Parse(ClaimDoToken(dono, "sub"));
            var (gerente, gerenteId) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Gerente);
            var (_, outroGerenteId) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Gerente);
            var (atendente, atendenteId) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Atendente);

            //Atendente: nem vê a equipe nem convida
            (await atendente.GetAsync("/api/v1/equipe")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await atendente.PostAsJsonAsync("/api/v1/convites", new { email = NovoEmail(), perfil = "Atendente" }))
                .StatusCode.Should().Be(HttpStatusCode.Forbidden);

            //Gerente: convida, mas não remove o dono, outro gerente nem a si mesmo
            (await gerente.PostAsJsonAsync("/api/v1/convites", new { email = NovoEmail(), perfil = "Gerente" }))
                .StatusCode.Should().Be(HttpStatusCode.Created);
            (await gerente.DeleteAsync($"/api/v1/equipe/{donoId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await gerente.DeleteAsync($"/api/v1/equipe/{outroGerenteId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await gerente.DeleteAsync($"/api/v1/equipe/{gerenteId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

            //Gerente remove o atendente, que perde o acesso na hora
            (await gerente.DeleteAsync($"/api/v1/equipe/{atendenteId}")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await atendente.GetAsync("/api/v1/clientes")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

            //Dono remove o gerente; o dono não remove a si mesmo
            (await dono.DeleteAsync($"/api/v1/equipe/{gerenteId}")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await dono.DeleteAsync($"/api/v1/equipe/{donoId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task EmpresaANaoVeNemCancelaConvitesNemRemovePessoasDaB()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Empresa A Equipe");
            var donoB = await CriarEmpresaELogarAsync(api, "Empresa B Equipe");
            var idConviteDaB = await ConvidarAsync(donoB, NovoEmail());
            var (_, atendenteDaB) = await CriarFuncionarioELogarAsync(api, donoB, Perfil.Atendente);

            var equipeA = await donoA.GetFromJsonAsync<JsonElement>("/api/v1/equipe");
            equipeA.GetProperty("convites").GetArrayLength().Should().Be(0);
            equipeA.GetProperty("membros").GetArrayLength().Should().Be(1);

            (await donoA.PatchAsync($"/api/v1/convites/cancelar/{idConviteDaB}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await donoA.DeleteAsync($"/api/v1/equipe/{atendenteDaB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            //O convite da B continua valendo
            (await donoB.GetFromJsonAsync<JsonElement>("/api/v1/equipe")).GetProperty("convites").GetArrayLength().Should().Be(1);
        }

        [Fact]
        public async Task ConviteInvalidoRetorna400EQuemJaEstaNaEquipeRetorna409()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Convite Inválido");

            var invalido = await dono.PostAsJsonAsync("/api/v1/convites", new { email = "email-ruim", perfil = "Dono" });
            invalido.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await invalido.Content.ReadFromJsonAsync<List<string>>()).Should()
                .Contain("Informe um endereço de email válido.")
                .And.Contain("Escolha o papel: Gerente ou Atendente.");

            (await dono.PostAsJsonAsync("/api/v1/convites", new { email = ClaimDoToken(dono, "email"), perfil = "Gerente" }))
                .StatusCode.Should().Be(HttpStatusCode.Conflict);

            //Conta nova com senha fraca: 400 e o convite continua valendo
            var email = NovoEmail();
            await ConvidarAsync(dono, email);
            var token = api.Emails.TokenDoLink(email, "convite");
            (await AceitarAsync(token, new { nome = "Fulano", senha = "123" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await AceitarAsync(token, new { nome = "Fulano", senha = Senha })).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        private static string NovoEmail() => $"{Guid.NewGuid():N}@convite.test";

        private static async Task<Guid> ConvidarAsync(HttpClient http, string email, string perfil = "Atendente")
        {
            var resposta = await http.PostAsJsonAsync("/api/v1/convites", new { email, perfil });
            resposta.StatusCode.Should().Be(HttpStatusCode.Created);
            return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        private Task<HttpResponseMessage> AceitarAsync(string token, object request) =>
            api.CreateClient().PostAsJsonAsync($"/api/v1/convites/{token}/aceitar", request);
    }
}
