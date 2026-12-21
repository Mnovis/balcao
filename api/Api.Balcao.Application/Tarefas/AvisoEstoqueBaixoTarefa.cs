using Api.Balcao.Application.DTOs;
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
    /// Tarefa repetida (Hangfire, toda manhã): avisa o Dono de cada empresa sobre produtos
    /// com saldo igual ou abaixo do estoque mínimo.
    /// </summary>
    public class AvisoEstoqueBaixoTarefa(
        IEmpresaRepository empresaRepository,
        IEscolherEmpresa escolherEmpresa,
        IModuloAtivoRepository moduloAtivoRepository,
        IProdutoService produtoService,
        IVinculoRepository vinculoRepository,
        IEmailService emailService,
        IBackgroundJobClient filaDeTarefas)
    {
        public const string Id = "aviso-estoque-baixo";

        //Toda manhã às 7h, no horário de Brasília
        public const string Horario = "0 7 * * *";

        /// <summary>
        /// Põe uma tarefa por empresa na fila. Se o e-mail de uma empresa falhar, só ela é tentada
        /// de novo, e as outras não recebem o aviso duas vezes.
        /// </summary>
        public async Task ExecutarAsync()
        {
            foreach (var empresa in await empresaRepository.ObterTodasAsync())
            {
                filaDeTarefas.Enqueue<AvisoEstoqueBaixoTarefa>(tarefa => tarefa.AvisarEmpresaAsync(empresa.Id));
            }
        }

        public async Task AvisarEmpresaAsync(Guid empresaId)
        {
            //Daqui em diante, toda consulta deste escopo enxerga só esta empresa (filtro global)
            escolherEmpresa.Escolher(empresaId);

            if (!await moduloAtivoRepository.EstaLigadoAsync(Modulo.Estoque)) return;

            var baixos = (await produtoService.ObterTodosProdutos())
                .Where(p => p.ativo && p.estoqueBaixo)
                .OrderBy(p => p.nome)
                .ToList();
            if (baixos.Count == 0) return;

            var empresa = await empresaRepository.ObterPorIdAsync(empresaId);
            var donos = (await vinculoRepository.ObterDaEmpresaAsync(empresaId))
                .Where(v => v.Perfil!.Nome == Perfil.Dono);

            var (assunto, html, texto) = MontarEmail(empresa!.Nome, baixos);
            foreach (var dono in donos)
            {
                await emailService.EnviarAsync(dono.Usuario!.Email, assunto, html, texto);
            }
        }

        public static (string Assunto, string Html, string Texto) MontarEmail(string empresa, List<ProdutoResponse> produtos)
        {
            var brasil = new CultureInfo("pt-BR");
            string Quantidade(decimal? valor) => (valor ?? 0).ToString("0.###", brasil);

            var assunto = produtos.Count == 1
                ? $"Estoque baixo na {empresa}: 1 produto"
                : $"Estoque baixo na {empresa}: {produtos.Count} produtos";

            var texto = new StringBuilder($"Bom dia! Estes produtos da {empresa} estão no estoque mínimo ou abaixo dele:\n\n");
            var html = new StringBuilder($"<p>Bom dia! Estes produtos da <strong>{WebUtility.HtmlEncode(empresa)}</strong> estão no estoque mínimo ou abaixo dele:</p><ul>");

            foreach (var p in produtos)
            {
                var linha = $"{p.nome}: saldo {Quantidade(p.saldo)} {p.unidade} (mínimo {Quantidade(p.estoqueMinimo)})";
                texto.AppendLine($"- {linha}");
                html.Append($"<li>{WebUtility.HtmlEncode(linha)}</li>");
            }

            texto.Append("\nLance as entradas no Balcão quando a mercadoria chegar.");
            html.Append("</ul><p>Lance as entradas no Balcão quando a mercadoria chegar.</p>");

            return (assunto, html.ToString(), texto.ToString());
        }
    }
}
