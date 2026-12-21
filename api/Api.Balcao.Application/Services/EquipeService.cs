using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Application.Services
{
    public class EquipeService(
        IVinculoRepository vinculoRepository,
        IConviteRepository conviteRepository,
        ITenantAtual tenantAtual) : IEquipeService
    {
        //Método para listar quem está na equipe e os convites ainda pendentes
        public async Task<EquipeResponse> ObterEquipe()
        {
            var vinculos = await vinculoRepository.ObterDaEmpresaAsync(tenantAtual.TenantId!.Value);

            var membros = vinculos
                .OrderBy(v => Array.IndexOf([Perfil.Dono, Perfil.Gerente, Perfil.Atendente], v.Perfil!.Nome))
                .ThenBy(v => v.Usuario!.Nome)
                .Select(Response)
                .ToList();

            var convites = (await conviteRepository.ObterPendentesAsync())
                .Select(c => new ConviteResponse(c.Id, c.Email, c.Perfil!.Nome, c.DataCadastro, c.ExpiraEm))
                .ToList();

            return new EquipeResponse(membros, convites);
        }

        //Método para tirar alguém da equipe. A pessoa perde o acesso na próxima chamada.
        public async Task<MembroResponse> RemoverMembro(Guid usuarioId)
        {
            var empresaId = tenantAtual.TenantId!.Value;

            var removido = await vinculoRepository.ObterAsync(usuarioId, empresaId)
                ?? throw new ApplicationException("Esta pessoa não faz parte da equipe.");

            //O papel de quem remove vem do banco (o mesmo que a API confere a cada chamada)
            var quemRemove = await vinculoRepository.ObterAsync(tenantAtual.UsuarioId!.Value, empresaId);

            if (quemRemove == null || !Perfil.PodeRemover(quemRemove.Perfil!.Nome, removido.Perfil!.Nome))
            {
                throw new UnauthorizedAccessException("Seu papel não permite remover esta pessoa.");
            }

            var response = Response(removido);
            await vinculoRepository.ExcluirAsync(removido);

            return response;
        }

        private static MembroResponse Response(Vinculo v) =>
            new(v.UsuarioId, v.Usuario?.Nome ?? string.Empty, v.Usuario?.Email ?? string.Empty, v.Perfil!.Nome, v.DataCadastro);
    }
}
