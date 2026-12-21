using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Hangfire;
using System.Globalization;
using System.Net;
using System.Text;

namespace Api.Balcao.Application.Tarefas
{
    /// <summary>
    /// Tarefa repetida (Hangfire, todo domingo): manda ao Dono e aos Gerentes de cada empresa
    /// os números dos últimos 7 dias, comparados com os 7 dias anteriores.
    /// </summary>
    public class ResumoSemanalTarefa(
        IEmpresaRepository empresaRepository,
        IEscolherEmpresa escolherEmpresa,
        IModuloAtivoRepository moduloAtivoRepository,
        IRelatorioService relatorioService,
        ILancamentoRepository lancamentoRepository,
        IVinculoRepository vinculoRepository,
        IEmailService emailService,
        IBackgroundJobClient filaDeTarefas)
    {
        public const string Id = "resumo-semanal";

        //Domingo às 18h, no horário de Brasília
        public const string Horario = "0 18 * * 0";

        private static readonly CultureInfo Brasil = new("pt-BR");

        //Uma tarefa por empresa na fila: se o e-mail de uma falhar, só ela é tentada de novo
        public async Task ExecutarAsync()
        {
            foreach (var empresa in await empresaRepository.ObterTodasAsync())
            {
                filaDeTarefas.Enqueue<ResumoSemanalTarefa>(tarefa => tarefa.ResumirEmpresaAsync(empresa.Id));
            }
        }

        public async Task ResumirEmpresaAsync(Guid empresaId)
        {
            //Daqui em diante, toda consulta deste escopo enxerga só esta empresa (filtro global)
            escolherEmpresa.Escolher(empresaId);

            if (!await moduloAtivoRepository.EstaLigadoAsync(Modulo.Relatorios)) return;

            //Os mesmos números do painel: hoje e os 6 dias antes dele
            var hoje = HorarioDeBrasilia.Hoje();
            var painel = await relatorioService.ObterPainel(hoje.AddDays(-6), hoje);

            //Tudo o que venceu e ninguém recebeu, de qualquer mês
            decimal? vencidas = painel.faturamento is null ? null
                : (await lancamentoRepository.ObterResumoAsync(DateOnly.MinValue, hoje, hoje)).AReceberVencido;

            var empresa = await empresaRepository.ObterPorIdAsync(empresaId);
            var destinatarios = (await vinculoRepository.ObterDaEmpresaAsync(empresaId))
                .Where(v => v.Perfil!.Nome is Perfil.Dono or Perfil.Gerente);

            var (assunto, html, texto) = MontarEmail(empresa!.Nome, painel, vencidas);
            foreach (var vinculo in destinatarios)
            {
                await emailService.EnviarAsync(vinculo.Usuario!.Email, assunto, html, texto);
            }
        }

        /// <summary>
        /// Uma linha por bloco do painel; o bloco de um módulo desligado não aparece.
        /// </summary>
        public static (string Assunto, string Html, string Texto) MontarEmail(string empresa, PainelResponse painel, decimal? aReceberVencido)
        {
            var linhas = new List<string>();

            if (painel.faturamento is { } f)
                linhas.Add($"Faturamento: {Dinheiro(f.total)} (semana anterior: {Dinheiro(f.totalAnterior)})");
            if (painel.pedidos is { } p)
                linhas.Add($"Pedidos entregues: {p.entregues} (semana anterior: {p.entreguesAnterior})");
            if (painel.agenda is { } a)
                linhas.Add($"Ocupação da agenda: {Porcentagem(a.ocupacao)} (semana anterior: {Porcentagem(a.ocupacaoAnterior)})");
            linhas.Add($"Clientes novos: {painel.clientes.novos} (semana anterior: {painel.clientes.novosAnterior})");
            if (aReceberVencido > 0)
                linhas.Add($"Contas a receber vencidas: {Dinheiro(aReceberVencido.Value)}");

            var periodo = $"{painel.de.ToString("dd/MM", Brasil)} a {painel.ate.ToString("dd/MM", Brasil)}";
            var assunto = $"Resumo da semana na {empresa}: {periodo}";

            var texto = new StringBuilder($"Boa noite! Os números da {empresa} de {periodo}:\n\n");
            var html = new StringBuilder($"<p>Boa noite! Os números da <strong>{WebUtility.HtmlEncode(empresa)}</strong> de {periodo}:</p><ul>");
            foreach (var linha in linhas)
            {
                texto.Append($"- {linha}\n");
                html.Append($"<li>{WebUtility.HtmlEncode(linha)}</li>");
            }
            texto.Append("\nO painel completo está no Balcão.");
            html.Append("</ul><p>O painel completo está no Balcão.</p>");

            return (assunto, html.ToString(), texto.ToString());
        }

        private static string Dinheiro(decimal valor) => valor.ToString("C", Brasil);

        private static string Porcentagem(double fracao) => fracao.ToString("0%", Brasil);
    }
}
