using Api.Balcao.Application.Helpers;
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
    /// O administrador da plataforma vê todas as empresas (só leitura) e nada além disso.
    /// </summary>
    [Collection("Api")]
    public class AdminTests(ApiFixture api)
    {
        [Fact]
        public async Task AdministradorVeTodasAsEmpresasComPlanoETamanho()
        {
            var donoPro = await CriarEmpresaELogarAsync(api, "Admin Ve Pro");
            await CriarFuncionarioELogarAsync(api, donoPro, Perfil.Gerente);
            await CriarEmpresaNoGratisAsync(api, "Admin Ve Gratis");
            var (admin, perfil) = await CriarAdministradorELogarAsync();

            perfil.Should().Be(Perfil.Administrador);
            var empresas = (await admin.GetFromJsonAsync<List<JsonElement>>("/api/v1/admin/empresas"))!
                .Where(e => e.GetProperty("nome").GetString()!.StartsWith("Admin Ve ")) //outros testes repetem nomes de empresa
                .ToDictionary(e => e.GetProperty("nome").GetString()!);

            empresas["Admin Ve Pro"].GetProperty("plano").GetString().Should().Be("Pro");
            empresas["Admin Ve Pro"].GetProperty("pessoas").GetInt32().Should().Be(2);
            empresas["Admin Ve Pro"].GetProperty("modulosLigados").GetInt32().Should().Be(5);
            empresas["Admin Ve Gratis"].GetProperty("plano").GetString().Should().Be("Gratis");
            empresas["Admin Ve Gratis"].GetProperty("modulosLigados").GetInt32().Should().Be(0);
        }

        [Fact]
        public async Task DonoNaoVeAPlataformaEAdministradorNaoAbreTelaDeEmpresa()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Admin Bloqueado");
            (await dono.GetAsync("/api/v1/admin/empresas")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await api.CreateClient().GetAsync("/api/v1/admin/empresas")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

            var (admin, _) = await CriarAdministradorELogarAsync();
            foreach (var tela in new[] { "/api/v1/clientes", "/api/v1/modulos", "/api/v1/assinatura", "/api/v1/pedidos" })
            {
                (await admin.GetAsync(tela)).StatusCode.Should().Be(HttpStatusCode.Forbidden, tela);
            }
        }

        [Fact]
        public async Task QuemDeixaDeSerAdministradorPerdeOAcessoNaHora()
        {
            var (admin, _) = await CriarAdministradorELogarAsync();
            var adminId = Guid.Parse(ClaimDoToken(admin, "sub"));

            using (var scope = api.Services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<DataContext>().Set<Usuario>()
                    .Where(u => u.Id == adminId).ExecuteUpdateAsync(s => s.SetProperty(u => u.AdministradorPlataforma, false));
            }

            (await admin.GetAsync("/api/v1/admin/empresas")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        //Cria o administrador direto no banco (não há tela para isso) e devolve ele logado e o perfil do login
        private async Task<(HttpClient Http, string Perfil)> CriarAdministradorELogarAsync()
        {
            var email = $"admin-{Guid.NewGuid():N}@teste.test";
            using (var scope = api.Services.CreateScope())
            {
                var dataContext = scope.ServiceProvider.GetRequiredService<DataContext>();
                dataContext.Add(new Usuario { Nome = "Admin", Email = email, Senha = SenhaHelper.GerarHash(Senha), AdministradorPlataforma = true });
                await dataContext.SaveChangesAsync();
            }

            var http = api.CreateClient();
            var login = await (await http.PostAsJsonAsync("/api/v1/usuarios/autenticar", new { email, senha = Senha }))
                .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
            http.DefaultRequestHeaders.Authorization = new("Bearer", login.GetProperty("accessToken").GetString());
            return (http, login.GetProperty("perfil").GetString()!);
        }
    }
}
