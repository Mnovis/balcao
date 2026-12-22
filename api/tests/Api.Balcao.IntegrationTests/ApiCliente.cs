using Api.Balcao.Application.Helpers;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Testing;
using Api.Balcao.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Atalhos para os testes: cria uma empresa nova e devolve um HttpClient já logado nela.
    /// </summary>
    public static class ApiCliente
    {
        public const string Senha = "Senha@123";

        /// <summary>
        /// Empresa no Pro (de cortesia) com todos os módulos ligados: os testes de cada módulo não dependem do plano.
        /// Para testar o plano, use CriarEmpresaNoGratisAsync.
        /// </summary>
        public static async Task<HttpClient> CriarEmpresaELogarAsync(ApiFixture api, string nomeEmpresa)
        {
            var http = await CriarEmpresaNoGratisAsync(api, nomeEmpresa);
            var empresaId = Guid.Parse(ClaimDoToken(http, "tenantId"));

            using var scope = api.Services.CreateScope();
            var dataContext = scope.ServiceProvider.GetRequiredService<DataContext>();
            dataContext.Add(new Assinatura { TenantId = empresaId, Plano = Plano.Pro, Status = StatusAssinatura.Ativa });
            await dataContext.SaveChangesAsync();
            await dataContext.Set<ModuloAtivo>().IgnoreQueryFilters().Where(m => m.TenantId == empresaId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Ativo, true));

            return http;
        }

        /// <summary>
        /// Empresa como sai do cadastro: plano Grátis, com os módulos desligados.
        /// </summary>
        public static async Task<HttpClient> CriarEmpresaNoGratisAsync(WebApplicationFactory<Program> api, string nomeEmpresa)
        {
            var email = $"{Guid.NewGuid():N}@teste.test";

            var http = api.CreateClient();
            var criar = await http.PostAsJsonAsync("/api/v1/empresas/criar", new
            {
                nomeEmpresa,
                segmento = "Teste",
                nome = $"Dono {nomeEmpresa}",
                email,
                senha = Senha
            });
            criar.EnsureSuccessStatusCode();

            return await LogarAsync(api, email, Senha);
        }

        public static async Task<HttpClient> LogarAsync(WebApplicationFactory<Program> api, string email, string senha)
        {
            var http = api.CreateClient();
            var login = await http.PostAsJsonAsync("/api/v1/usuarios/autenticar", new { email, senha });
            login.EnsureSuccessStatusCode();
            var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();

            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return http;
        }

        /// <summary>
        /// Põe uma pessoa nova na empresa do dono com o papel pedido, direto no banco, e devolve ela logada.
        /// </summary>
        public static async Task<(HttpClient Http, Guid UsuarioId)> CriarFuncionarioELogarAsync(ApiFixture api, HttpClient dono, string perfil)
        {
            var empresaId = Guid.Parse(new JsonWebToken(dono.DefaultRequestHeaders.Authorization!.Parameter!).GetClaim("tenantId").Value);
            var email = $"{Guid.NewGuid():N}@teste.test";

            using (var scope = api.Services.CreateScope())
            {
                var perfilId = (await scope.ServiceProvider.GetRequiredService<IPerfilRepository>().ObterPorNomeAsync(perfil))!.Id;
                var usuario = new Usuario { Nome = $"{perfil} de teste", Email = email, Senha = SenhaHelper.GerarHash(Senha) };
                usuario.Vinculos = [new Vinculo { Usuario = usuario, EmpresaId = empresaId, PerfilId = perfilId }];
                await scope.ServiceProvider.GetRequiredService<IUsuarioRepository>().InserirAsync(usuario);

                return (await LogarAsync(api, email, Senha), usuario.Id);
            }
        }

        /// <summary>
        /// Lê um claim do token do HttpClient logado (ex.: "email", "tenantId", "sub").
        /// </summary>
        public static string ClaimDoToken(HttpClient http, string nome) =>
            new JsonWebToken(http.DefaultRequestHeaders.Authorization!.Parameter!).GetClaim(nome).Value;

        public static async Task<Guid> CriarClienteAsync(HttpClient http, object cliente)
        {
            var resposta = await http.PostAsJsonAsync("/api/v1/clientes", cliente);
            resposta.EnsureSuccessStatusCode();
            return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        public static async Task<List<string>> NomesDosClientesAsync(HttpClient http)
        {
            var clientes = await http.GetFromJsonAsync<List<JsonElement>>("/api/v1/clientes");
            return clientes!.Select(c => c.GetProperty("nome").GetString()!).ToList();
        }
    }
}
