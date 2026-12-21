using Api.Balcao.Domain.Entities;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    [Collection("Api")]
    public class LancamentosTests(ApiFixture api)
    {
        //Um mês que já passou (tudo em aberto nele está vencido) e um que ainda vai chegar
        private const string MesPassado = "2025-03";
        private const string MesFuturo = "2099-05";

        [Fact]
        public async Task LancaPagaEditaEExcluiSoOQueEstaEmAberto()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Caixa Lancar");

            var aluguel = await LancarAsync(dono, "Despesa", "Aluguel da loja", "Aluguel", 2500m, $"{MesFuturo}-05");
            aluguel.GetProperty("situacao").GetString().Should().Be("Aberto");
            var id = aluguel.GetProperty("id").GetGuid();

            var editado = await dono.PutAsJsonAsync($"/api/v1/lancamentos/{id}", Corpo("Despesa", "Aluguel de maio", "Aluguel", 2600m, $"{MesFuturo}-10"));
            (await editado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("valor").GetDecimal().Should().Be(2600m);

            var pago = await (await dono.PatchAsync($"/api/v1/lancamentos/pagar/{id}", null)).Content.ReadFromJsonAsync<JsonElement>();
            pago.GetProperty("situacao").GetString().Should().Be("Pago");
            pago.GetProperty("pagoEm").GetDateTime().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

            (await dono.PatchAsync($"/api/v1/lancamentos/pagar/{id}", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await dono.PutAsJsonAsync($"/api/v1/lancamentos/{id}", Corpo("Despesa", "Outro", "Aluguel", 1m, $"{MesFuturo}-10")))
                .StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await dono.DeleteAsync($"/api/v1/lancamentos/{id}")).StatusCode.Should().Be(HttpStatusCode.Conflict);

            var aberto = (await LancarAsync(dono, "Despesa", "Conta de luz", "Contas", 310.40m, $"{MesFuturo}-20")).GetProperty("id").GetGuid();
            (await dono.DeleteAsync($"/api/v1/lancamentos/{aberto}")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await dono.GetAsync($"/api/v1/lancamentos/{aberto}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task ResumoDoMesSomaCentavosESeparaOVencido()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Caixa Resumo");

            var recebida = (await LancarAsync(dono, "Receita", "Venda balcão", "Venda", 0.10m, $"{MesPassado}-02")).GetProperty("id").GetGuid();
            await dono.PatchAsync($"/api/v1/lancamentos/pagar/{recebida}", null);
            await LancarAsync(dono, "Receita", "Venda balcão", "Venda", 0.20m, $"{MesPassado}-03"); //vencida
            await LancarAsync(dono, "Despesa", "Fornecedor", "Fornecedor", 99.99m, $"{MesPassado}-04"); //vencida
            await LancarAsync(dono, "Receita", "Outro mês", "Venda", 1000m, $"{MesPassado[..4]}-04-01");

            var resumo = await dono.GetFromJsonAsync<JsonElement>($"/api/v1/lancamentos/resumo?mes={MesPassado}");
            resumo.GetProperty("recebido").GetDecimal().Should().Be(0.10m);
            resumo.GetProperty("aReceber").GetDecimal().Should().Be(0.20m);
            resumo.GetProperty("aReceberVencido").GetDecimal().Should().Be(0.20m);
            resumo.GetProperty("aPagar").GetDecimal().Should().Be(99.99m);
            resumo.GetProperty("aPagarVencido").GetDecimal().Should().Be(99.99m);
            resumo.GetProperty("saldo").GetDecimal().Should().Be(0.10m);

            var vencidas = await dono.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={MesPassado}&situacao=vencido");
            vencidas.Should().HaveCount(2);
            (await dono.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={MesPassado}&tipo=Receita")).Should().HaveCount(2);

            (await dono.GetAsync("/api/v1/lancamentos?mes=dezembro")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await dono.GetAsync($"/api/v1/lancamentos?mes={MesPassado}&situacao=atrasado")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task AtendenteSoConsultaEFinanceiroDesligadoBloqueia()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Caixa Papeis");
            var (atendente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Atendente);
            var id = (await LancarAsync(dono, "Receita", "Venda", "Venda", 50m, $"{MesFuturo}-01")).GetProperty("id").GetGuid();

            (await atendente.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={MesFuturo}")).Should().ContainSingle();
            (await atendente.PostAsJsonAsync("/api/v1/lancamentos", Corpo("Receita", "Venda", "Venda", 1m, $"{MesFuturo}-01")))
                .StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await atendente.PatchAsync($"/api/v1/lancamentos/pagar/{id}", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

            (await dono.PutAsJsonAsync("/api/v1/modulos/financeiro", new { ativo = false })).EnsureSuccessStatusCode();
            (await dono.GetAsync("/api/v1/lancamentos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task EmpresaANaoVeNemPagaLancamentosDaBNemUsaClienteDela()
        {
            var empresaA = await CriarEmpresaELogarAsync(api, "Caixa A");
            var empresaB = await CriarEmpresaELogarAsync(api, "Caixa B");

            var idB = (await LancarAsync(empresaB, "Receita", "Comissão", "Comissão", 3000m, $"{MesFuturo}-15")).GetProperty("id").GetGuid();
            var clienteB = await empresaB.PostAsJsonAsync("/api/v1/clientes", new { nome = "Cliente da B" });
            var clienteBId = (await clienteB.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

            (await empresaA.GetFromJsonAsync<List<JsonElement>>($"/api/v1/lancamentos?mes={MesFuturo}")).Should().BeEmpty();
            (await empresaA.GetFromJsonAsync<JsonElement>($"/api/v1/lancamentos/resumo?mes={MesFuturo}")).GetProperty("aReceber").GetDecimal().Should().Be(0);
            (await empresaA.GetAsync($"/api/v1/lancamentos/{idB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.PatchAsync($"/api/v1/lancamentos/pagar/{idB}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.DeleteAsync($"/api/v1/lancamentos/{idB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            var comClienteDaB = await empresaA.PostAsJsonAsync("/api/v1/lancamentos",
                new { tipo = "Receita", descricao = "Venda", categoria = "Venda", valor = 10m, vencimento = $"{MesFuturo}-01", clienteId = clienteBId });
            comClienteDaB.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await empresaB.GetFromJsonAsync<JsonElement>($"/api/v1/lancamentos/{idB}")).GetProperty("situacao").GetString().Should().Be("Aberto");

            //Cliente com lançamento não pode ser excluído
            await empresaB.PostAsJsonAsync("/api/v1/lancamentos",
                new { tipo = "Receita", descricao = "Venda", categoria = "Venda", valor = 10m, vencimento = $"{MesFuturo}-01", clienteId = clienteBId });
            (await empresaB.DeleteAsync($"/api/v1/clientes/{clienteBId}")).StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task PedidoEntregueViraUmaReceitaPagaQueSoMudaPeloPedido()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Caixa Pedido");
            var lanche = await PedidosTests.CriarProdutoAsync(dono, "X-Tudo", 32.90m, controlaEstoque: false);
            var cliente = await CriarClienteAsync(dono, new { nome = "Mesa 4" });
            var criado = await PedidosTests.CriarPedidoAsync(dono, "Pedido", cliente, (lanche, 2));
            var pedidoId = (await criado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

            //Em preparo e pronto ainda não são venda
            await dono.PatchAsync($"/api/v1/pedidos/avancar/{pedidoId}", null);
            await dono.PatchAsync($"/api/v1/pedidos/avancar/{pedidoId}", null);
            (await dono.GetFromJsonAsync<List<JsonElement>>("/api/v1/lancamentos")).Should().BeEmpty();

            (await dono.PatchAsync($"/api/v1/pedidos/avancar/{pedidoId}", null)).EnsureSuccessStatusCode();

            var receita = (await dono.GetFromJsonAsync<List<JsonElement>>("/api/v1/lancamentos")).Should().ContainSingle().Subject;
            receita.GetProperty("tipo").GetString().Should().Be("Receita");
            receita.GetProperty("categoria").GetString().Should().Be("Venda");
            receita.GetProperty("valor").GetDecimal().Should().Be(65.80m);
            receita.GetProperty("situacao").GetString().Should().Be("Pago");
            receita.GetProperty("clienteNome").GetString().Should().Be("Mesa 4");
            receita.GetProperty("pedidoId").GetGuid().Should().Be(pedidoId);

            var id = receita.GetProperty("id").GetGuid();
            var editar = await dono.PutAsJsonAsync($"/api/v1/lancamentos/{id}", Corpo("Receita", "Outra", "Venda", 1m, "2099-01-01"));
            editar.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await editar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()
                .Should().Be("Não é possível editar a receita de um pedido: ela vem do pedido entregue.");
            (await dono.DeleteAsync($"/api/v1/lancamentos/{id}")).StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task ComFinanceiroDesligadoEntregarNaoCriaReceita()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Caixa Desligado");
            var lanche = await PedidosTests.CriarProdutoAsync(dono, "X-Salada", 28m, controlaEstoque: false);
            var criado = await PedidosTests.CriarPedidoAsync(dono, "Pedido", null, (lanche, 1));
            var pedidoId = (await criado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

            (await dono.PutAsJsonAsync("/api/v1/modulos/financeiro", new { ativo = false })).EnsureSuccessStatusCode();
            for (var i = 0; i < 3; i++) (await dono.PatchAsync($"/api/v1/pedidos/avancar/{pedidoId}", null)).EnsureSuccessStatusCode();
            (await dono.PutAsJsonAsync("/api/v1/modulos/financeiro", new { ativo = true })).EnsureSuccessStatusCode();

            (await dono.GetFromJsonAsync<List<JsonElement>>("/api/v1/lancamentos")).Should().BeEmpty();
        }

        #region Auxiliares

        private static object Corpo(string tipo, string descricao, string categoria, decimal valor, string vencimento) =>
            new { tipo, descricao, categoria, valor, vencimento };

        private static async Task<JsonElement> LancarAsync(HttpClient empresa, string tipo, string descricao, string categoria, decimal valor, string vencimento)
        {
            var resposta = await empresa.PostAsJsonAsync("/api/v1/lancamentos", Corpo(tipo, descricao, categoria, valor, vencimento));
            resposta.StatusCode.Should().Be(HttpStatusCode.Created);
            return await resposta.Content.ReadFromJsonAsync<JsonElement>();
        }

        #endregion
    }
}
