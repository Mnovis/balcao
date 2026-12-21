using Api.Balcao.Application.Interfaces;
using Api.Balcao.Autorizacao;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize(Policy = Politicas.AdministradorDaPlataforma)] //Só quem cuida da plataforma
    [Route("api/v1/admin")]
    [ApiController]
    public class AdminController(IAdminService adminService) : ControllerBase
    {
        //Só leitura: empresas, plano e tamanho. Nenhum dado de negócio (clientes, pedidos, valores) sai daqui.
        [HttpGet("empresas")]
        public async Task<IActionResult> GetEmpresasAsync()
        {
            return Ok(await adminService.ListarEmpresas()); //HTTP OK (200)
        }
    }
}
