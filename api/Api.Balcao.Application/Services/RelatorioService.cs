using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Caching.Memory;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// Monta o painel com o período pedido e o período anterior de mesmo tamanho.
    /// Só entram os blocos dos módulos ligados; clientes novos aparecem sempre.
    /// O resultado fica 60 segundos no cache da memória da API.
    /// </summary>
    public class RelatorioService(
        IRelatorioRepository relatorioRepository,
        IModuloAtivoRepository moduloAtivoRepository,
        ILancamentoRepository lancamentoRepository,
        ITenantAtual tenantAtual,
        IMemoryCache cache) : IRelatorioService
    {
        public static readonly TimeSpan TempoNoCache = TimeSpan.FromSeconds(60);

        public const int PeriodoMaximoEmDias = 366;

        //ponytail: horário de funcionamento fixo (8h às 20h, segunda a sábado) para a ocupação.
        //Quando cada empresa precisar do seu, vira uma configuração por empresa (e por recurso).
        private const double HorasAbertasPorDia = 12;

        public async Task<PainelResponse> ObterPainel(DateOnly? de, DateOnly? ate)
        {
            var (inicio, fim) = Periodo(de, ate);
            var financeiro = await Ligado(Modulo.Financeiro);
            var pedidos = await Ligado(Modulo.Pedidos);
            var agenda = await Ligado(Modulo.Agenda);

            //A empresa vem na chave: sem ela, duas empresas com o mesmo período receberiam o mesmo painel.
            //Os módulos também: ligar ou desligar um muda os blocos na hora, sem esperar o cache vencer.
            var chave = $"painel:{tenantAtual.TenantId}:{inicio:yyyy-MM-dd}:{fim:yyyy-MM-dd}:{financeiro}:{pedidos}:{agenda}";
            if (cache.TryGetValue(chave, out PainelResponse? guardado)) return guardado!;

            var dias = fim.DayNumber - inicio.DayNumber + 1;
            var anteriorFim = inicio.AddDays(-1);
            var anteriorInicio = anteriorFim.AddDays(-(dias - 1));

            var painel = new PainelResponse(
                inicio, fim, anteriorInicio, anteriorFim, DateTime.UtcNow,
                financeiro ? await Faturamento(inicio, fim, anteriorInicio) : null,
                pedidos ? await Pedidos(inicio, fim, anteriorInicio) : null,
                agenda ? await Agenda(inicio, fim, anteriorInicio) : null,
                await Clientes(inicio, fim, anteriorInicio));

            //ponytail: cache na memória de um processo só. Com mais de uma API no ar, cada uma tem o seu
            //(o pior caso é calcular de novo); um cache compartilhado (Redis) só se isso pesar.
            cache.Set(chave, painel, TempoNoCache);
            return painel;
        }

        //Lançamentos com vencimento no período, como na tela do financeiro
        public async Task<ArquivoCsv> ExportarLancamentos(DateOnly? de, DateOnly? ate)
        {
            var (inicio, fim) = Periodo(de, ate);
            var hoje = HorarioDeBrasilia.Hoje();
            var lancamentos = await lancamentoRepository.ObterDoPeriodoAsync(inicio, fim.AddDays(1));

            var linhas = lancamentos.Select(l => new string?[]
            {
                l.Vencimento.ToString("dd/MM/yyyy"),
                l.Tipo.ToString(),
                l.Descricao,
                l.Categoria,
                l.Cliente?.Nome,
                Csv.Dinheiro(l.Valor),
                l.Pago ? "Pago" : l.VencidoEm(hoje) ? "Vencido" : "Aberto",
                l.PagoEm is DateTime pagoEm ? HorarioDeBrasilia.Converter(pagoEm).ToString("dd/MM/yyyy HH:mm") : null
            });

            return new ArquivoCsv(
                $"lancamentos-{inicio:yyyy-MM-dd}-a-{fim:yyyy-MM-dd}.csv",
                Csv.Montar([["Vencimento", "Tipo", "Descrição", "Categoria", "Cliente", "Valor", "Situação", "Pago em"], .. linhas]));
        }

        //Pedidos e orçamentos feitos no período, com a data e a hora de Brasília
        public async Task<ArquivoCsv> ExportarPedidos(DateOnly? de, DateOnly? ate)
        {
            var (inicio, fim) = Periodo(de, ate);
            var pedidos = await relatorioRepository.PedidosParaExportarAsync(Utc(inicio), Utc(fim.AddDays(1)));

            var linhas = pedidos.Select(p => new string?[]
            {
                HorarioDeBrasilia.Converter(p.Data).ToString("dd/MM/yyyy HH:mm"),
                p.Tipo.ToString(),
                p.Status.ToString(),
                p.Cliente,
                string.Join(", ", p.Itens.Select(i => $"{Csv.Quantidade(i.Quantidade)}x {i.Produto}")),
                Csv.Dinheiro(p.Total),
                p.Observacoes
            });

            return new ArquivoCsv(
                $"pedidos-{inicio:yyyy-MM-dd}-a-{fim:yyyy-MM-dd}.csv",
                Csv.Montar([["Data", "Tipo", "Status", "Cliente", "Itens", "Total", "Observações"], .. linhas]));
        }

        #region Blocos

        private async Task<FaturamentoDoPainel> Faturamento(DateOnly inicio, DateOnly fim, DateOnly anteriorInicio)
        {
            var porDia = (await relatorioRepository.ReceitasRecebidasPorDiaAsync(Utc(inicio), Utc(fim.AddDays(1))))
                .ToDictionary(d => d.Dia, d => d.Valor);
            var anterior = await relatorioRepository.ReceitasRecebidasPorDiaAsync(Utc(anteriorInicio), Utc(inicio));

            return new FaturamentoDoPainel(
                porDia.Values.Sum(),
                anterior.Sum(d => d.Valor),
                //Todos os dias do período, com zero onde não entrou nada: o gráfico não pula dias
                Dias(inicio, fim).Select(dia => new ValorDoDia(dia, porDia.GetValueOrDefault(dia))).ToList());
        }

        private async Task<PedidosDoPainel> Pedidos(DateOnly inicio, DateOnly fim, DateOnly anteriorInicio)
        {
            var porStatus = await relatorioRepository.PedidosPorStatusAsync(Utc(inicio), Utc(fim.AddDays(1)));
            var anterior = await relatorioRepository.PedidosPorStatusAsync(Utc(anteriorInicio), Utc(inicio));
            var maisVendidos = await relatorioRepository.MaisVendidosAsync(Utc(inicio), Utc(fim.AddDays(1)), 5);

            static int Entregues(IEnumerable<Domain.Models.QuantidadePorStatus> lista) =>
                lista.Where(s => s.Status == StatusPedido.Entregue).Sum(s => s.Quantidade);

            return new PedidosDoPainel(
                Entregues(porStatus),
                Entregues(anterior),
                porStatus.OrderBy(s => s.Status).Select(s => new StatusDoPainel(s.Status.ToString(), s.Quantidade)).ToList(),
                maisVendidos.Select(p => new ProdutoDoPainel(p.Nome, p.Quantidade, p.Valor)).ToList());
        }

        private async Task<AgendaDoPainel> Agenda(DateOnly inicio, DateOnly fim, DateOnly anteriorInicio)
        {
            var horas = (await relatorioRepository.HorasMarcadasPorRecursoAsync(Utc(inicio), Utc(fim.AddDays(1))))
                .ToDictionary(h => h.RecursoId, h => h.Horas);
            var horasAnteriores = (await relatorioRepository.HorasMarcadasPorRecursoAsync(Utc(anteriorInicio), Utc(inicio)))
                .Sum(h => h.Horas);

            //Recursos ativos, mais algum desativado que ainda teve horário no período
            var recursos = (await relatorioRepository.RecursosAsync()).Where(r => r.Ativo || horas.ContainsKey(r.Id)).ToList();

            var abertasPorRecurso = HorasAbertas(inicio, fim);
            var abertas = abertasPorRecurso * recursos.Count;
            var marcadas = horas.Values.Sum();

            return new AgendaDoPainel(
                Math.Round(marcadas, 2),
                abertas,
                Fracao(marcadas, abertas),
                Fracao(horasAnteriores, HorasAbertas(anteriorInicio, inicio.AddDays(-1)) * recursos.Count),
                recursos
                    .Select(r => new RecursoDoPainel(r.Nome, Math.Round(horas.GetValueOrDefault(r.Id), 2), Fracao(horas.GetValueOrDefault(r.Id), abertasPorRecurso)))
                    .OrderByDescending(r => r.ocupacao)
                    .ToList());
        }

        private async Task<ClientesDoPainel> Clientes(DateOnly inicio, DateOnly fim, DateOnly anteriorInicio)
        {
            var porDia = (await relatorioRepository.ClientesNovosPorDiaAsync(Utc(inicio), Utc(fim.AddDays(1))))
                .ToDictionary(d => d.Dia, d => d.Quantidade);
            var anterior = await relatorioRepository.ClientesNovosPorDiaAsync(Utc(anteriorInicio), Utc(inicio));

            return new ClientesDoPainel(
                porDia.Values.Sum(),
                anterior.Sum(d => d.Quantidade),
                Dias(inicio, fim).Select(dia => new QuantidadeDoDia(dia, porDia.GetValueOrDefault(dia))).ToList());
        }

        #endregion

        #region Métodos auxiliares

        private static (DateOnly Inicio, DateOnly Fim) Periodo(DateOnly? de, DateOnly? ate)
        {
            var fim = ate ?? HorarioDeBrasilia.Hoje();
            var inicio = de ?? fim.AddDays(-29);

            if (inicio > fim) throw Erro("A data inicial deve ser antes da data final.");
            if (fim.DayNumber - inicio.DayNumber + 1 > PeriodoMaximoEmDias) throw Erro($"O período pode ter no máximo {PeriodoMaximoEmDias} dias.");

            return (inicio, fim);
        }

        private async Task<bool> Ligado(Modulo modulo) => await moduloAtivoRepository.EstaLigadoAsync(modulo);

        private static DateTime Utc(DateOnly dia) => HorarioDeBrasilia.InicioDoDia(dia);

        private static IEnumerable<DateOnly> Dias(DateOnly inicio, DateOnly fim) =>
            Enumerable.Range(0, fim.DayNumber - inicio.DayNumber + 1).Select(inicio.AddDays);

        //Segunda a sábado, 12 horas por dia
        private static double HorasAbertas(DateOnly inicio, DateOnly fim) =>
            Dias(inicio, fim).Count(d => d.DayOfWeek != DayOfWeek.Sunday) * HorasAbertasPorDia;

        //Arredondamento comum (0,03125 vira 0,0313), e não o "para o par" que o Math.Round usa por padrão
        private static double Fracao(double parte, double todo) => todo == 0 ? 0 : Math.Round(parte / todo, 4, MidpointRounding.AwayFromZero);

        private static ValidationException Erro(string mensagem) =>
            new([new ValidationFailure(string.Empty, mensagem)]);

        #endregion
    }
}
