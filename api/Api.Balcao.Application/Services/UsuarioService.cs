using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Application.Services
{
    public class UsuarioService(IUsuarioRepository usuarioRepository, JwtTokenHelper jwtTokenHelper) : IUsuarioService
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

            #region Se o usuário não existir, a senha estiver errada ou não houver empresa: acesso negado

            //Na etapa 1 cada pessoa tem uma empresa; a escolha entre várias chega com os convites
            var vinculo = usuario?.Vinculos?.FirstOrDefault();

            if (usuario == null || !senhaConfere || vinculo == null)
            {
                //Mesma mensagem para todos os casos, para não revelar se o email existe
                throw new ApplicationException("Acesso negado. Email ou senha inválidos.");
            }

            #endregion

            #region Gerar o token do usuário

            var (accessToken, expiracao) = jwtTokenHelper.GerarToken(
                usuario.Id, usuario.Email, vinculo.EmpresaId, vinculo.Perfil!.Nome);

            #endregion

            #region Retornar os dados do usuário autenticado

            return new AutenticarUsuarioResponse(
                    usuario.Id,
                    usuario.Nome,
                    usuario.Email,
                    vinculo.EmpresaId,
                    vinculo.Empresa!.Nome,
                    vinculo.Perfil.Nome,
                    DateTime.UtcNow,
                    expiracao,
                    accessToken
                );

            #endregion
        }
    }
}
