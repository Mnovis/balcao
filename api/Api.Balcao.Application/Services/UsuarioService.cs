using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Application.Services
{
    public class UsuarioService(
        IUsuarioRepository usuarioRepository,
        ITenantAtual tenantAtual,
        JwtTokenHelper jwtTokenHelper) : IUsuarioService
    {
        //Hash de uma senha qualquer, usado quando o email não existe: assim a resposta demora o
        //mesmo tempo e ninguém descobre quais emails têm conta medindo o tempo
        private static readonly string HashFalso = SenhaHelper.GerarHash(Guid.NewGuid().ToString());

        //Método para autenticar o usuário
        public async Task<AutenticarUsuarioResponse> AutenticarUsuario(AutenticarUsuarioRequest request)
        {
            #region Obter o usuário pelo email e conferir a senha

            var email = request.email?.Trim().ToLowerInvariant() ?? string.Empty;
            var usuario = await usuarioRepository.ObterPorEmailAsync(email);

            var senhaConfere = SenhaHelper.Verificar(request.senha ?? string.Empty, usuario?.Senha ?? HashFalso);

            #endregion

            var vinculos = usuario?.Vinculos ?? [];

            #region Administrador da plataforma: entra sem empresa

            if (usuario is { AdministradorPlataforma: true } && senhaConfere && vinculos.Count == 0)
            {
                var (tokenDoAdministrador, expiracaoDoAdministrador) = jwtTokenHelper.GerarTokenDeAdministrador(usuario.Id, usuario.Email);
                return new AutenticarUsuarioResponse(usuario.Id, usuario.Nome, usuario.Email, null, null, Perfil.Administrador,
                    DateTime.UtcNow, expiracaoDoAdministrador, tokenDoAdministrador, []);
            }

            #endregion

            #region Se o usuário não existir, a senha estiver errada ou não houver empresa: acesso negado

            if (usuario == null || !senhaConfere || vinculos.Count == 0)
            {
                //Mesma mensagem para todos os casos, para não revelar se o email existe
                throw new ApplicationException("Acesso negado. Email ou senha inválidos.");
            }

            #endregion

            #region Escolher a empresa: a pedida, ou a única que a pessoa tem

            Vinculo? vinculo;

            if (request.empresaId is Guid empresaId)
            {
                vinculo = vinculos.FirstOrDefault(v => v.EmpresaId == empresaId)
                    ?? throw new ApplicationException("Acesso negado. Você não faz parte desta empresa.");
            }
            else
            {
                vinculo = vinculos.Count == 1 ? vinculos[0] : null;
            }

            //Várias empresas e nenhuma escolhida: devolve a lista, sem token
            if (vinculo == null)
            {
                return new AutenticarUsuarioResponse(
                    usuario.Id, usuario.Nome, usuario.Email, null, null, null, DateTime.UtcNow, null, null, Empresas(usuario));
            }

            #endregion

            return GerarAcesso(usuario, vinculo);
        }

        //Método para trocar de empresa sem digitar a senha de novo (a pessoa já está logada)
        public async Task<AutenticarUsuarioResponse> TrocarEmpresa(TrocarEmpresaRequest request)
        {
            return await EntrarNaEmpresa(tenantAtual.UsuarioId ?? Guid.Empty, request.empresaId);
        }

        //Método para gerar o acesso da pessoa numa empresa dela (troca de empresa e aceite de convite)
        public async Task<AutenticarUsuarioResponse> EntrarNaEmpresa(Guid usuarioId, Guid empresaId)
        {
            var usuario = await usuarioRepository.ObterPorIdAsync(usuarioId);

            var vinculo = usuario?.Vinculos?.FirstOrDefault(v => v.EmpresaId == empresaId)
                ?? throw new UnauthorizedAccessException("Você não faz parte desta empresa.");

            return GerarAcesso(usuario!, vinculo);
        }

        /// <summary>
        /// Gera o token da empresa do vínculo e monta a resposta do login.
        /// </summary>
        private AutenticarUsuarioResponse GerarAcesso(Usuario usuario, Vinculo vinculo)
        {
            var (accessToken, expiracao) = jwtTokenHelper.GerarToken(
                usuario.Id, usuario.Email, vinculo.EmpresaId, vinculo.Perfil!.Nome);

            return new AutenticarUsuarioResponse(
                    usuario.Id,
                    usuario.Nome,
                    usuario.Email,
                    vinculo.EmpresaId,
                    vinculo.Empresa!.Nome,
                    vinculo.Perfil.Nome,
                    DateTime.UtcNow,
                    expiracao,
                    accessToken,
                    Empresas(usuario)
                );
        }

        //Todas as empresas da pessoa, em ordem alfabética (para a escolha e para o "trocar empresa")
        private static List<EmpresaDoUsuarioResponse> Empresas(Usuario usuario)
        {
            return usuario.Vinculos!
                .Select(v => new EmpresaDoUsuarioResponse(v.EmpresaId, v.Empresa!.Nome, v.Perfil!.Nome))
                .OrderBy(e => e.empresa)
                .ToList();
        }
    }
}
