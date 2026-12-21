using Api.Balcao.Application.Helpers;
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
    /// Os três papéis na mesma empresa: cada endpoint deixa passar só quem a tabela de papéis permite,
    /// e quem sai da empresa (ou muda de papel) perde o acesso na hora, mesmo com o token ainda no prazo.
    /// </summary>
    [Collection("Api")]
    public class PapeisTests(ApiFixture api)
    {
        private static readonly object NovoProduto = new { nome = "Refrigerante lata", preco = 6m, unidade = "un", controlaEstoque = true };

        [Fact]
        public async Task AtendenteVendeEConsultaMasNaoMexeNoEstoque()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Papéis Atendente");
            var produto = await CriarProdutoAsync(dono);
            (await dono.PostAsJsonAsync($"/api/v1/produtos/{produto}/movimentos", new { tipo = "Entrada", quantidade = 10 })).EnsureSuccessStatusCode();
            var (atendente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Atendente);

            //Pode: consultar produtos e estoque, cadastrar cliente e registrar pedido
            (await atendente.GetAsync("/api/v1/produtos")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await atendente.GetAsync($"/api/v1/produtos/{produto}/movimentos")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await atendente.PostAsJsonAsync("/api/v1/clientes", new { nome = "Cliente do balcão" })).StatusCode.Should().Be(HttpStatusCode.Created);
            (await atendente.PostAsJsonAsync("/api/v1/pedidos", new { tipo = "Pedido", itens = new[] { new { produtoId = produto, quantidade = 1 } } }))
                .StatusCode.Should().Be(HttpStatusCode.Created);

            //Não pode: cadastrar, editar, desativar produto nem lançar movimento
            (await atendente.PostAsJsonAsync("/api/v1/produtos", NovoProduto)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await atendente.PutAsJsonAsync($"/api/v1/produtos/{produto}", NovoProduto)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await atendente.PatchAsync($"/api/v1/produtos/desativar/{produto}", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await atendente.PostAsJsonAsync($"/api/v1/produtos/{produto}/movimentos", new { tipo = "Entrada", quantidade = 5 }))
                .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task GerenteCuidaDoEstoqueMasNaoDosModulos()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Papéis Gerente");
            var (gerente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Gerente);

            var produto = await CriarProdutoAsync(gerente);
            (await gerente.PostAsJsonAsync($"/api/v1/produtos/{produto}/movimentos", new { tipo = "Entrada", quantidade = 5 }))
                .StatusCode.Should().Be(HttpStatusCode.Created);

            (await gerente.PutAsJsonAsync("/api/v1/modulos/pedidos", new { ativo = false })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task QuemSaiDaEmpresaPerdeOAcessoNaHora()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Papéis Saída");
            var (atendente, usuarioId) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Atendente);
            (await atendente.GetAsync("/api/v1/clientes")).StatusCode.Should().Be(HttpStatusCode.OK);

            await NoBancoAsync(banco => banco.Set<Vinculo>().Where(v => v.UsuarioId == usuarioId).ExecuteDeleteAsync());

            //O mesmo token, ainda no prazo, já não entra
            (await atendente.GetAsync("/api/v1/clientes")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task TokenComPapelAntigoPerdeOAcesso()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Tijolo Papéis Rebaixado");
            var (gerente, usuarioId) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Gerente);

            var atendenteId = await NoBancoAsync(banco => banco.Set<Perfil>().Where(p => p.Nome == Perfil.Atendente).Select(p => p.Id).SingleAsync());
            await NoBancoAsync(banco => banco.Set<Vinculo>().Where(v => v.UsuarioId == usuarioId)
                .ExecuteUpdateAsync(v => v.SetProperty(x => x.PerfilId, atendenteId)));

            //O token ainda diz "Gerente", mas o banco diz "Atendente": precisa entrar de novo
            (await gerente.GetAsync("/api/v1/clientes")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task TokenAssinadoSemVinculoRetorna401()
        {
            //Assinatura certa, mas a pessoa e a empresa não existem
            var (token, _) = api.Services.GetRequiredService<JwtTokenHelper>()
                .GerarToken(Guid.NewGuid(), "ninguem@teste.test", Guid.NewGuid(), Perfil.Dono);
            var http = api.CreateClient();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            (await http.GetAsync("/api/v1/clientes")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        private static async Task<Guid> CriarProdutoAsync(HttpClient http)
        {
            var resposta = await http.PostAsJsonAsync("/api/v1/produtos", NovoProduto);
            resposta.StatusCode.Should().Be(HttpStatusCode.Created);
            return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        private async Task<T> NoBancoAsync<T>(Func<DataContext, Task<T>> acao)
        {
            using var scope = api.Services.CreateScope();
            return await acao(scope.ServiceProvider.GetRequiredService<DataContext>());
        }
    }
}
