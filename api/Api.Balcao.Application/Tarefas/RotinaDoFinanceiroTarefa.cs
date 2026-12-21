using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Hangfire;
using System.Globalization;
using System.Net;

namespace Api.Balcao.Application.Tarefas
{
    /// <summary>
    /// Tarefa repetida (Hangfire, toda manhã): gera as mensalidades do mês de cada empresa
    /// e avisa por e-mail quem tem mensalidade vencida.
    /// </summary>
    public class RotinaDoFinanceiroTarefa(
        IEmpresaRepository empresaRepository,
        IEscolherEmpresa escolherEmpresa,
        IModuloAtivoRepository moduloAtivoRepository,
        IMensalidadeService mensalidadeService,
        ILancamentoRepository lancamentoRepository,
        IEmailService emailService,
        IBackgroundJobClient filaDeTarefas)
    {
        public const string Id = "rotina-do-financeiro";

        //Toda manhã às 6h, no horário de Brasília (antes do aviso de estoque das 7h)
        public const string Horario = "0 6 * * *";

        /// <summary>
        /// Põe uma tarefa por empresa na fila: se uma empresa falhar, só ela é tentada de novo.
        /// Rodar duas vezes no mesmo dia não duplica nada.
        /// </summary>
        public async Task ExecutarAsync()
        {
            foreach (var empresa in await empresaRepository.ObterTodasAsync())
            {
                filaDeTarefas.Enqueue<RotinaDoFinanceiroTarefa>(tarefa => tarefa.RodarEmpresaAsync(empresa.Id));
            }
        }

        public async Task RodarEmpresaAsync(Guid empresaId)
        {
            //Daqui em diante, toda consulta deste escopo enxerga só esta empresa (filtro global)
            escolherEmpresa.Escolher(empresaId);

            if (!await moduloAtivoRepository.EstaLigadoAsync(Modulo.Financeiro)) return;

            var hoje = HorarioDeBrasilia.Hoje();
            await mensalidadeService.GerarMensalidadesDoMes(hoje);
            await AvisarVencidasAsync(empresaId, hoje);
        }

        /// <summary>
        /// Um e-mail por mensalidade vencida, uma vez só: cada envio marca o lançamento logo depois.
        /// Se um envio falhar, a nova tentativa do Hangfire manda só os que faltaram.
        /// </summary>
        private async Task AvisarVencidasAsync(Guid empresaId, DateOnly hoje)
        {
            var vencidas = await lancamentoRepository.ObterMensalidadesVencidasSemAvisoAsync(hoje);
            if (vencidas.Count == 0) return;

            var empresa = await empresaRepository.ObterPorIdAsync(empresaId);

            foreach (var lancamento in vencidas)
            {
                var (assunto, html, texto) = MontarEmail(empresa!.Nome, lancamento);
                await emailService.EnviarAsync(lancamento.Cliente!.Email!, assunto, html, texto);

                lancamento.AvisoVencidoEnviadoEm = DateTime.UtcNow;
                await lancamentoRepository.AtualizarAsync(lancamento);
            }
        }

        public static (string Assunto, string Html, string Texto) MontarEmail(string empresa, Lancamento lancamento)
        {
            var brasil = new CultureInfo("pt-BR");
            var cliente = lancamento.Cliente!.Nome;
            var valor = lancamento.Valor.ToString("C", brasil);
            var venceu = lancamento.Vencimento.ToString("dd/MM/yyyy", brasil);

            var assunto = $"Sua mensalidade na {empresa} venceu em {lancamento.Vencimento.ToString("dd/MM", brasil)}";

            var texto = $"""
                Olá, {cliente}!

                A mensalidade "{lancamento.Descricao}", de {valor}, venceu em {venceu} e ainda está em aberto na {empresa}.

                Se você já pagou, desconsidere este aviso.
                """;

            //Nomes vindos do cadastro passam pelo HtmlEncode: um "<script>" no nome vira texto
            var html = $"""
                <p>Olá, {WebUtility.HtmlEncode(cliente)}!</p>
                <p>A mensalidade <strong>{WebUtility.HtmlEncode(lancamento.Descricao)}</strong>, de {valor}, venceu em {venceu}
                e ainda está em aberto na <strong>{WebUtility.HtmlEncode(empresa)}</strong>.</p>
                <p>Se você já pagou, desconsidere este aviso.</p>
                """;

            return (assunto, html, texto);
        }
    }
}
