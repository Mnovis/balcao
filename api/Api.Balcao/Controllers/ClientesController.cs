using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize] //Só com token: sem ele a resposta é 401
    [Route("api/v1/clientes")]
    [ApiController]
    public class ClientesController(IClienteService clienteService) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> PostAsync(ClienteRequest request)
        {
            try
            {
                var response = await clienteService.CriarCliente(request);

                return StatusCode(201, response); //HTTP CREATED (201)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutAsync(Guid id, ClienteRequest request)
        {
            try
            {
                var response = await clienteService.AtualizarCliente(id, request);

                return Ok(response); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(Guid id)
        {
            try
            {
                var response = await clienteService.ExcluirCliente(id);

                return Ok(response); //HTTP OK (200)
            }
            catch (ConflitoException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync()
        {
            var response = await clienteService.ObterTodosClientes();

            return Ok(response); //HTTP OK (200)
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(Guid id)
        {
            try
            {
                var response = await clienteService.ObterClientePorId(id);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
