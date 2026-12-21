using Api.Balcao.Application.Interfaces;
using Api.Balcao.Autorizacao;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Filters;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize(Policy = Politicas.PodeVerRelatorios)] //Só Dono e Gerente: o Atendente recebe 403
    [ModuloAtivo(Modulo.Relatorios)] //Relatórios desligado: 403
    [Route("api/v1/relatorios")]
    [ApiController]
    public class RelatoriosController(IRelatorioService relatorioService) : ControllerBase
    {
        //?de=2026-12-01&ate=2026-12-31: dias de Brasília, os dois inclusos. Sem datas: os últimos 30 dias.
        [HttpGet("painel")]
        public async Task<IActionResult> GetPainelAsync([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate)
        {
            try
            {
                return Ok(await relatorioService.ObterPainel(de, ate)); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
        }

        //CSV dos lançamentos com vencimento no período. Exige também o Financeiro ligado.
        [HttpGet("lancamentos.csv")]
        [ModuloAtivo(Modulo.Financeiro)]
        public async Task<IActionResult> GetLancamentosCsvAsync([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate)
        {
            try
            {
                var arquivo = await relatorioService.ExportarLancamentos(de, ate);
                return File(arquivo.conteudo, "text/csv; charset=utf-8", arquivo.nome); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
        }

        //CSV dos pedidos e orçamentos feitos no período. Exige também o módulo de Pedidos ligado.
        [HttpGet("pedidos.csv")]
        [ModuloAtivo(Modulo.Pedidos)]
        public async Task<IActionResult> GetPedidosCsvAsync([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate)
        {
            try
            {
                var arquivo = await relatorioService.ExportarPedidos(de, ate);
                return File(arquivo.conteudo, "text/csv; charset=utf-8", arquivo.nome); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
        }
    }
}
