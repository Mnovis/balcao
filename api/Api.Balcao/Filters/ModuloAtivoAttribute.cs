using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Api.Balcao.Filters
{
    /// <summary>
    /// Barra a chamada com 403 quando o módulo está desligado na empresa do token,
    /// antes de chegar no controller. Esconder o menu no front não protege nada: quem protege é isto.
    /// Uso: [ModuloAtivo(Modulo.Pedidos)] no controller ou no método.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ModuloAtivoAttribute(Modulo modulo) : Attribute, IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var repository = context.HttpContext.RequestServices.GetRequiredService<IModuloAtivoRepository>();

            if (!await repository.EstaLigadoAsync(modulo))
            {
                context.Result = new ObjectResult(new { mensagem = $"O módulo {modulo} está desligado para esta empresa." })
                {
                    StatusCode = StatusCodes.Status403Forbidden //HTTP FORBIDDEN (403)
                };
                return;
            }

            await next();
        }
    }
}
