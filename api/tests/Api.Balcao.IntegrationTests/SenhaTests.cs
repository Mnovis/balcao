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
    /// "Esqueci minha senha": link de uso único por e-mail, que vale 1 hora,
    /// e a mesma resposta para quem tem e quem não tem conta.
    /// </summary>
    [Collection("Api")]
    public class SenhaTests(ApiFixture api)
    {
        private const string SenhaNova = "Nova@4567";

        [Fact]
        public async Task EsqueciASenhaRecebeOLinkETrocaUmaVezSo()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Senha");
            var email = ClaimDoToken(dono, "email");

            (await EsqueciAsync(email)).StatusCode.Should().Be(HttpStatusCode.OK);
            api.Emails.Para(email).Should().ContainSingle();
            var token = api.Emails.TokenDoLink(email, "redefinir-senha");

            //Senha fraca: 400 e o link continua valendo
            (await RedefinirAsync(token, "123")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await RedefinirAsync(token, SenhaNova)).StatusCode.Should().Be(HttpStatusCode.OK);

            //A senha nova entra e a antiga não
            (await LoginAsync(email, SenhaNova)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await LoginAsync(email, Senha)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

            //O mesmo link não serve duas vezes
            (await RedefinirAsync(token, "Outra@7890")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task EmailSemContaTemAMesmaRespostaENaoRecebeNada()
        {
            var comConta = ClaimDoToken(await CriarEmpresaELogarAsync(api, "Tijolo Senha Resposta"), "email");
            var semConta = $"{Guid.NewGuid():N}@ninguem.test";

            var respostaComConta = await (await EsqueciAsync(comConta)).Content.ReadAsStringAsync();
            var respostaSemConta = await EsqueciAsync(semConta);

            respostaSemConta.StatusCode.Should().Be(HttpStatusCode.OK);
            (await respostaSemConta.Content.ReadAsStringAsync()).Should().Be(respostaComConta);
            api.Emails.Para(semConta).Should().BeEmpty();
        }

        [Fact]
        public async Task LinkVencidoOuInventadoNaoServe()
        {
            var email = ClaimDoToken(await CriarEmpresaELogarAsync(api, "Tijolo Senha Vencida"), "email");
            await EsqueciAsync(email);
            var token = api.Emails.TokenDoLink(email, "redefinir-senha");

            using (var scope = api.Services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<DataContext>().Set<RedefinicaoSenha>()
                    .Where(r => r.Usuario!.Email == email)
                    .ExecuteUpdateAsync(r => r.SetProperty(x => x.ExpiraEm, DateTime.UtcNow.AddMinutes(-1)));
            }

            (await RedefinirAsync(token, SenhaNova)).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await RedefinirAsync("token-inventado", SenhaNova)).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await LoginAsync(email, Senha)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task UsarUmLinkInvalidaOsOutrosPedidos()
        {
            var email = ClaimDoToken(await CriarEmpresaELogarAsync(api, "Tijolo Senha Dois Links"), "email");
            await EsqueciAsync(email);
            var primeiro = api.Emails.TokenDoLink(email, "redefinir-senha");
            await EsqueciAsync(email);
            var segundo = api.Emails.TokenDoLink(email, "redefinir-senha");

            (await RedefinirAsync(segundo, SenhaNova)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await RedefinirAsync(primeiro, "Outra@7890")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        private Task<HttpResponseMessage> EsqueciAsync(string email) =>
            api.CreateClient().PostAsJsonAsync("/api/v1/usuarios/esqueci-senha", new { email });

        private Task<HttpResponseMessage> RedefinirAsync(string token, string senha) =>
            api.CreateClient().PostAsJsonAsync("/api/v1/usuarios/redefinir-senha", new { token, senha });

        private Task<HttpResponseMessage> LoginAsync(string email, string senha) =>
            api.CreateClient().PostAsJsonAsync("/api/v1/usuarios/autenticar", new { email, senha });
    }
}
