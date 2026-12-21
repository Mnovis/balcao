using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using FluentValidation;
using FluentValidation.Results;

namespace Api.Balcao.Application.Services
{
    public class ModuloService(
        IModuloAtivoRepository moduloAtivoRepository,
        IAssinaturaRepository assinaturaRepository) : IModuloService
    {
        //Método para listar todos os módulos com a situação na empresa logada
        public async Task<List<ModuloResponse>> ObterModulos()
        {
            var ligados = await moduloAtivoRepository.ObterLigadosAsync();
            var valem = Assinatura.ModulosQueValem(ligados, await assinaturaRepository.ProValeAsync());

            return Enum.GetValues<Modulo>()
                .Select(modulo => new ModuloResponse(
                    modulo.ToString(),
                    valem.Contains(modulo),
                    ligados.Contains(modulo) && !valem.Contains(modulo)))
                .ToList();
        }

        //Método para ligar ou desligar um módulo na empresa logada
        public async Task<ModuloResponse> AlterarModulo(string nomeModulo, ModuloRequest request)
        {
            #region Verificar se o módulo existe

            if (!Enum.TryParse<Modulo>(nomeModulo, ignoreCase: true, out var modulo) || !Enum.IsDefined(modulo))
            {
                throw new ApplicationException("Módulo não encontrado.");
            }

            #endregion

            #region Verificar se a requisição diz se o módulo fica ligado

            if (request.ativo is not bool ativo)
            {
                throw new ValidationException([new ValidationFailure("ativo", "Informe se o módulo fica ligado (ativo: true ou false).")]);
            }

            #endregion

            #region Verificar o limite do plano Grátis

            var ligados = await moduloAtivoRepository.ObterLigadosAsync();
            var pro = await assinaturaRepository.ProValeAsync();

            if (ativo && !pro && ligados.Count(m => m != modulo) >= Assinatura.ModulosNoGratis)
            {
                throw new ValidationException([new ValidationFailure("ativo",
                    $"O plano Grátis permite {Assinatura.ModulosNoGratis} módulos. Assine o Pro para ligar mais.")]);
            }

            #endregion

            #region Gravar a situação do módulo (cria a linha na primeira vez)

            var moduloAtivo = await moduloAtivoRepository.ObterPorModuloAsync(modulo);

            if (moduloAtivo is null)
            {
                await moduloAtivoRepository.InserirAsync(new ModuloAtivo { Modulo = modulo, Ativo = ativo });
            }
            else
            {
                moduloAtivo.Ativo = ativo;
                moduloAtivo.DataAtualizacao = DateTime.UtcNow;
                await moduloAtivoRepository.AtualizarAsync(moduloAtivo);
            }

            #endregion

            return (await ObterModulos()).Single(m => m.modulo == modulo.ToString());
        }
    }
}
