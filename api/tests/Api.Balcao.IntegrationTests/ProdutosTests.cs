using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    [Collection("Api")]
    public class ProdutosTests(ApiFixture api)
    {
        private static object Pao(string? sku = "PAO-01") => new
        {
            nome = "Pão de hambúrguer",
            sku,
            preco = 0m,
            custo = 1.25m,
            unidade = "un",
            estoqueMinimo = 50m,
            controlaEstoque = true
        };

        [Fact]
        public async Task CadastraEditaDesativaEReativaProduto()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Hamburgueria Produtos");

            var criado = await empresa.PostAsJsonAsync("/api/v1/produtos", Pao(sku: " pao-01 "));
            criado.StatusCode.Should().Be(HttpStatusCode.Created);
            var produto = await criado.Content.ReadFromJsonAsync<JsonElement>();
            var id = produto.GetProperty("id").GetGuid();
            produto.GetProperty("sku").GetString().Should().Be("PAO-01");
            produto.GetProperty("ativo").GetBoolean().Should().BeTrue();

            var editado = await empresa.PutAsJsonAsync($"/api/v1/produtos/{id}", new
            {
                nome = "Pão brioche",
                sku = "PAO-01",
                preco = 2.50m,
                unidade = "un",
                estoqueMinimo = 40m,
                controlaEstoque = true
            });
            editado.StatusCode.Should().Be(HttpStatusCode.OK);
            (await editado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("preco").GetDecimal().Should().Be(2.50m);

            (await empresa.PatchAsync($"/api/v1/produtos/desativar/{id}", null)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await empresa.GetFromJsonAsync<JsonElement>($"/api/v1/produtos/{id}")).GetProperty("ativo").GetBoolean().Should().BeFalse();

            (await empresa.PatchAsync($"/api/v1/produtos/ativar/{id}", null)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await empresa.GetFromJsonAsync<JsonElement>($"/api/v1/produtos/{id}")).GetProperty("ativo").GetBoolean().Should().BeTrue();
        }

        [Fact]
        public async Task EmpresaANaoLeEditaNemDesativaProdutoDaEmpresaB()
        {
            var empresaA = await CriarEmpresaELogarAsync(api, "Empresa A Produtos");
            var empresaB = await CriarEmpresaELogarAsync(api, "Empresa B Produtos");
            var idDaB = (await (await empresaB.PostAsJsonAsync("/api/v1/produtos", Pao()))
                .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

            (await empresaA.GetFromJsonAsync<List<JsonElement>>("/api/v1/produtos")).Should().BeEmpty();
            (await empresaA.GetAsync($"/api/v1/produtos/{idDaB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.PutAsJsonAsync($"/api/v1/produtos/{idDaB}", Pao())).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.PatchAsync($"/api/v1/produtos/desativar/{idDaB}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);

            var daB = await empresaB.GetFromJsonAsync<JsonElement>($"/api/v1/produtos/{idDaB}");
            daB.GetProperty("nome").GetString().Should().Be("Pão de hambúrguer");
            daB.GetProperty("ativo").GetBoolean().Should().BeTrue();
        }

        [Fact]
        public async Task SkuRepetidoNaMesmaEmpresaRetorna409MasOutraEmpresaPodeUsar()
        {
            var empresaA = await CriarEmpresaELogarAsync(api, "Empresa A SKU");
            var empresaB = await CriarEmpresaELogarAsync(api, "Empresa B SKU");

            (await empresaA.PostAsJsonAsync("/api/v1/produtos", Pao())).StatusCode.Should().Be(HttpStatusCode.Created);

            var repetido = await empresaA.PostAsJsonAsync("/api/v1/produtos", Pao(sku: "pao-01"));
            repetido.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await repetido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()
                .Should().Be("Já existe um produto com o SKU PAO-01.");

            (await empresaB.PostAsJsonAsync("/api/v1/produtos", Pao())).StatusCode.Should().Be(HttpStatusCode.Created);

            //Sem SKU não conflita com nada
            (await empresaA.PostAsJsonAsync("/api/v1/produtos", Pao(sku: null))).StatusCode.Should().Be(HttpStatusCode.Created);
            (await empresaA.PostAsJsonAsync("/api/v1/produtos", Pao(sku: null))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Fact]
        public async Task ProdutoInvalidoRetorna400ComMensagens()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Validação Produtos");

            var resposta = await empresa.PostAsJsonAsync("/api/v1/produtos", new { nome = "", preco = -5m });

            resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await resposta.Content.ReadFromJsonAsync<List<string>>()).Should()
                .Contain("Informe o nome do produto.")
                .And.Contain("O preço não pode ser negativo.")
                .And.Contain("Informe a unidade do produto (un, kg, saco...).");
        }

        [Fact]
        public async Task ProdutosSoSaoBloqueadosComEstoqueEPedidosDesligados()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Sem Estoque");

            //Só Pedidos ligado: a lanchonete ainda cadastra os lanches que vende
            (await empresa.PutAsJsonAsync("/api/v1/modulos/estoque", new { ativo = false })).EnsureSuccessStatusCode();
            (await empresa.PostAsJsonAsync("/api/v1/produtos", Pao())).StatusCode.Should().Be(HttpStatusCode.Created);

            (await empresa.PutAsJsonAsync("/api/v1/modulos/pedidos", new { ativo = false })).EnsureSuccessStatusCode();
            var bloqueada = await empresa.GetAsync("/api/v1/produtos");
            bloqueada.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await bloqueada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()
                .Should().Be("Os módulos Estoque e Pedidos estão desligados para esta empresa.");
        }
    }
}
