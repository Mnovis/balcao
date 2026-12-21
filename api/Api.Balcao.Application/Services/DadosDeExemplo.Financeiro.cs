using Api.Balcao.Application.Helpers;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Infrastructure.Contexts;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// O caixa de exemplo de cada empresa, com datas contadas a partir de hoje: sempre há algo pago,
    /// algo em aberto e algo vencido, em qualquer dia em que o sistema subir.
    /// As receitas dos pedidos entregues nascem em DadosDeExemplo.Pedidos.cs, como na API.
    /// </summary>
    public partial class DadosDeExemplo
    {
        private static void CriarCaixaDaHamburgueria(Caixa c)
        {
            c.Despesa("Aluguel do salão", "Aluguel", 3200.00m, dias: -15, pago: true);
            c.Despesa("Distribuidor de bebidas (NF 8812)", "Fornecedor", 420.00m, dias: -3, pago: true);
            c.Despesa("Açougue: blend bovino", "Fornecedor", 336.00m, dias: -2, pago: true);
            c.Despesa("Gás de cozinha", "Contas", 280.00m, dias: -1, pago: false);
            c.Despesa("Conta de luz", "Contas", 689.40m, dias: 5, pago: false);
        }

        private static void CriarCaixaDaLojaDeMaterial(Caixa c)
        {
            c.Despesa("Frete das entregas", "Fornecedor", 850.00m, dias: -4, pago: true);
            c.Despesa("Energia", "Contas", 412.30m, dias: -3, pago: false);
            c.Despesa("Fornecedor de cimento (NF 4521)", "Fornecedor", 3480.00m, dias: 12, pago: false);
        }

        private static void CriarCaixaDaAcademia(Caixa c, Dictionary<string, Guid> clientes)
        {
            //Mês passado e este mês de cada aluno. A Joana atrasou o mês passado: recebe o aviso de vencida.
            c.Mensalidade(clientes["Gabriel Alves"], "Plano mensal (manhã)", 129.90m, dia: 5, mesPassadoPago: true, esteMesPago: true);
            c.Mensalidade(clientes["Helena Duarte"], "Pilates 2x por semana", 189.90m, dia: 10, mesPassadoPago: true, esteMesPago: true);
            c.Mensalidade(clientes["Igor Pacheco"], "Plano anual (parcela)", 99.90m, dia: 15, mesPassadoPago: true, esteMesPago: false);
            c.Mensalidade(clientes["Joana Freitas"], "Plano mensal", 129.90m, dia: 10, mesPassadoPago: false, esteMesPago: false);
            c.Mensalidade(clientes["Marina Teixeira"], "Plano mensal (noite)", 129.90m, dia: 20, mesPassadoPago: true, esteMesPago: false);

            c.Despesa("Aluguel do galpão", "Aluguel", 4800.00m, dias: -12, pago: true);
            c.Despesa("Conta de luz", "Contas", 1240.55m, dias: -1, pago: false);
            c.Despesa("Manutenção das esteiras", "Fornecedor", 650.00m, dias: 6, pago: false);
        }

        private static void CriarCaixaDaImobiliaria(Caixa c, Dictionary<string, Guid> clientes)
        {
            //Comissões dos meses anteriores, para o faturamento do painel ter histórico
            c.Receita("Comissão: aluguel no Recreio", "Comissão", 3100.00m, dias: -52, pago: true, clientes["Wanda Lopes"]);
            c.Receita("Comissão: venda da sala no Centro", "Comissão", 9800.00m, dias: -37, pago: true);
            c.Receita("Taxa de administração (3 imóveis)", "Serviço", 1350.00m, dias: -32, pago: true);
            c.Receita("Comissão: aluguel em Botafogo", "Comissão", 2650.00m, dias: -21, pago: true, clientes["Vinícius Cardoso"]);
            c.Receita("Comissão: aluguel na Tijuca", "Comissão", 2300.00m, dias: -8, pago: true, clientes["Tiago Moreira"]);
            c.Receita("Taxa de administração (3 imóveis)", "Serviço", 1350.00m, dias: -2, pago: false);
            c.Receita("Comissão: venda do apartamento em Botafogo", "Comissão", 18000.00m, dias: 10, pago: false, clientes["Úrsula Campos"]);

            c.Despesa("Aluguel do escritório", "Aluguel", 4200.00m, dias: -15, pago: true);
            c.Despesa("Anúncios nos portais", "Serviço", 890.00m, dias: 3, pago: false);
        }

        /// <summary>
        /// Atalhos para gravar o caixa sem login: todo registro recebe o TenantId da empresa.
        /// "dias" conta a partir de hoje (negativo: já venceu). O que está pago foi pago no vencimento.
        /// </summary>
        private sealed class Caixa(DataContext dataContext, Guid tenantId)
        {
            private readonly DateOnly _hoje = HorarioDeBrasilia.Hoje();
            private readonly DateTime _agora = DateTime.UtcNow;

            public void Receita(string descricao, string categoria, decimal valor, int dias, bool pago, Guid? clienteId = null) =>
                Lancar(new Lancamento { Tipo = TipoLancamento.Receita, Descricao = descricao, Categoria = categoria, Valor = valor, ClienteId = clienteId },
                    _hoje.AddDays(dias), pago);

            public void Despesa(string descricao, string categoria, decimal valor, int dias, bool pago) =>
                Lancar(new Lancamento { Tipo = TipoLancamento.Despesa, Descricao = descricao, Categoria = categoria, Valor = valor },
                    _hoje.AddDays(dias), pago);

            //A mensalidade existe há dois meses e meio, e o mês passado e este já foram gerados (como a tarefa da manhã faria)
            public void Mensalidade(Guid clienteId, string descricao, decimal valor, int dia, bool mesPassadoPago, bool esteMesPago)
            {
                var mensalidade = new Mensalidade
                {
                    TenantId = tenantId,
                    ClienteId = clienteId,
                    Descricao = descricao,
                    Valor = valor,
                    DiaVencimento = dia,
                    DataCadastro = _agora.AddDays(-75)
                };
                dataContext.Add(mensalidade);

                var esteMes = mensalidade.VencimentoNoMesDe(_hoje);
                Lancar(mensalidade.GerarLancamento(esteMes.AddMonths(-1)), esteMes.AddMonths(-1), mesPassadoPago);
                Lancar(mensalidade.GerarLancamento(esteMes), esteMes, esteMesPago);
            }

            private void Lancar(Lancamento lancamento, DateOnly vencimento, bool pago)
            {
                lancamento.TenantId = tenantId;
                lancamento.Vencimento = vencimento;
                //Pago ao meio-dia de Brasília (15h UTC) do vencimento; o que vence no futuro foi pago antes, agora
                lancamento.PagoEm = !pago ? null
                    : vencimento > _hoje ? _agora
                    : vencimento.ToDateTime(new TimeOnly(15, 0), DateTimeKind.Utc);
                lancamento.DataCadastro = _agora.AddDays(-75);
                dataContext.Add(lancamento);
            }
        }
    }
}
