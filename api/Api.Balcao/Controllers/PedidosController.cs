using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Filters;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize] //Só com token: sem ele a resposta é 401
    [ModuloAtivo(Modulo.Pedidos)] //Pedidos desligado: 403 em todos os métodos
    [Route("api/v1/pedidos")]
    [ApiController]
    public class PedidosController(IPedidoService pedidoService) : ControllerBase
    {
        //Cria um pedido ou um orçamento ("tipo": "Pedido" ou "Orcamento")
        [HttpPost]
        public async Task<IActionResult> PostAsync(PedidoRequest request)
        {
            try
            {
                var response = await pedidoService.CriarPedido(request);

                return StatusCode(201, response); //HTTP CREATED (201)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
            catch (ConflitoException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409): sem estoque
            }
        }

        [HttpPatch("avancar/{id}")]
        public async Task<IActionResult> AvancarAsync(Guid id)
        {
            return await AlterarAsync(() => pedidoService.AvancarPedido(id));
        }

        [HttpPatch("cancelar/{id}")]
        public async Task<IActionResult> CancelarAsync(Guid id)
        {
            return await AlterarAsync(() => pedidoService.CancelarPedido(id));
        }

        [HttpPatch("converter/{id}")]
        public async Task<IActionResult> ConverterAsync(Guid id)
        {
            return await AlterarAsync(() => pedidoService.ConverterOrcamento(id));
        }

        //Filtros opcionais: ?tipo=Orcamento&status=Aberto
        [HttpGet]
        public async Task<IActionResult> GetAllAsync([FromQuery] TipoPedido? tipo, [FromQuery] StatusPedido? status)
        {
            var response = await pedidoService.ObterTodosPedidos(tipo, status);

            return Ok(response); //HTTP OK (200)
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(Guid id)
        {
            try
            {
                var response = await pedidoService.ObterPedidoPorId(id);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        private async Task<IActionResult> AlterarAsync(Func<Task<PedidoResponse>> alteracao)
        {
            try
            {
                var response = await alteracao();

                return Ok(response); //HTTP OK (200)
            }
            catch (ConflitoException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409): passo de status proibido ou sem estoque
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
