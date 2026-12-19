using Api.Balcao.Domain.Enums;
using Api.Balcao.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Controller que só existe nos testes, para provar o filtro [ModuloAtivo]
    /// antes de os controllers de pedidos e estoque existirem.
    /// </summary>
    [Authorize]
    [Route("api/v1/teste")]
    [ApiController]
    public class ModuloDeTesteController : ControllerBase
    {
        [ModuloAtivo(Modulo.Pedidos)]
        [HttpGet("pedidos")]
        public IActionResult GetPedidos() => Ok(new { mensagem = "Módulo Pedidos ligado" });
    }
}
