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

        public static async Task<HttpClient> CriarEmpresaELogarAsync(ApiFixture api, string nomeEmpresa)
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

        public static async Task<HttpClient> LogarAsync(ApiFixture api, string email, string senha)
        {
            var http = api.CreateClient();
            var login = await http.PostAsJsonAsync("/api/v1/usuarios/autenticar", new { email, senha });
            login.EnsureSuccessStatusCode();
            var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();

            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return http;
        }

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
