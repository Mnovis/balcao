using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Hangfire;

namespace Api.Balcao.Application.Tarefas
{
    /// <summary>
    /// Tarefa repetida (Hangfire, toda manhã): gera as mensalidades do mês de cada empresa.
    /// </summary>
    public class RotinaDoFinanceiroTarefa(
        IEmpresaRepository empresaRepository,
        IEscolherEmpresa escolherEmpresa,
        IModuloAtivoRepository moduloAtivoRepository,
        IMensalidadeService mensalidadeService,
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

            await mensalidadeService.GerarMensalidadesDoMes(HorarioDeBrasilia.Hoje());
        }
    }
}
