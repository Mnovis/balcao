using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Api.Balcao.Filters
{
    /// <summary>
    /// Barra a chamada com 403 quando o módulo está desligado na empresa do token,
    /// antes de chegar no controller. Esconder o menu no front não protege nada: quem protege é isto.
    /// Uso: [ModuloAtivo(Modulo.Pedidos)]. Com vários módulos, basta um deles estar ligado:
    /// [ModuloAtivo(Modulo.Estoque, Modulo.Pedidos)].
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ModuloAtivoAttribute(params Modulo[] modulos) : Attribute, IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var repository = context.HttpContext.RequestServices.GetRequiredService<IModuloAtivoRepository>();

            foreach (var modulo in modulos)
            {
                if (await repository.EstaLigadoAsync(modulo))
                {
                    await next();
                    return;
                }
            }

            var mensagem = modulos.Length == 1
                ? $"O módulo {modulos[0]} está desligado para esta empresa."
                : $"Os módulos {string.Join(" e ", modulos)} estão desligados para esta empresa.";

            context.Result = new ObjectResult(new { mensagem })
            {
                StatusCode = StatusCodes.Status403Forbidden //HTTP FORBIDDEN (403)
            };
        }
    }
}
