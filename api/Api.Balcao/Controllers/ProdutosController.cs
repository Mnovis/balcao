using Api.Balcao.Autorizacao;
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
    [ModuloAtivo(Modulo.Estoque, Modulo.Pedidos)] //Produtos servem ao estoque e aos pedidos: 403 só com os dois desligados
    [Route("api/v1/produtos")]
    [ApiController]
    public class ProdutosController(IProdutoService produtoService) : ControllerBase
    {
        [Authorize(Policy = Politicas.PodeEditarEstoque)] //Atendente só consulta: 403
        [HttpPost]
        public async Task<IActionResult> PostAsync(ProdutoRequest request)
        {
            try
            {
                var response = await produtoService.CriarProduto(request);

                return StatusCode(201, response); //HTTP CREATED (201)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
            catch (ConflitoException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409)
            }
        }

        [Authorize(Policy = Politicas.PodeEditarEstoque)] //Atendente só consulta: 403
        [HttpPut("{id}")]
        public async Task<IActionResult> PutAsync(Guid id, ProdutoRequest request)
        {
            try
            {
                var response = await produtoService.AtualizarProduto(id, request);

                return Ok(response); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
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

        [Authorize(Policy = Politicas.PodeEditarEstoque)] //Atendente só consulta: 403
        [HttpPatch("desativar/{id}")]
        public async Task<IActionResult> DesativarAsync(Guid id)
        {
            return await AlterarSituacaoAsync(id, ativo: false);
        }

        [Authorize(Policy = Politicas.PodeEditarEstoque)] //Atendente só consulta: 403
        [HttpPatch("ativar/{id}")]
        public async Task<IActionResult> AtivarAsync(Guid id)
        {
            return await AlterarSituacaoAsync(id, ativo: true);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync()
        {
            var response = await produtoService.ObterTodosProdutos();

            return Ok(response); //HTTP OK (200)
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(Guid id)
        {
            try
            {
                var response = await produtoService.ObterProdutoPorId(id);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        private async Task<IActionResult> AlterarSituacaoAsync(Guid id, bool ativo)
        {
            try
            {
                var response = await produtoService.AlterarSituacaoProduto(id, ativo);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
