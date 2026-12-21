using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;
using Hangfire;
using Microsoft.Extensions.Configuration;

namespace Api.Balcao.Application.Services
{
    public class SenhaService(
        IUsuarioRepository usuarioRepository,
        IRedefinicaoSenhaRepository redefinicaoSenhaRepository,
        ITransacao transacao,
        IBackgroundJobClient filaDeTarefas,
        IConfiguration configuration) : ISenhaService
    {
        //Método para pedir o link de senha nova. A resposta é a mesma com ou sem conta,
        //para ninguém descobrir quais emails estão cadastrados.
        //ponytail: sem limite de pedidos por email ou por IP; pôr um rate limit antes de ir para o ar (etapa 8).
        public async Task EsqueciSenha(string email)
        {
            var usuario = await usuarioRepository.ObterPorEmailAsync(email?.Trim().ToLowerInvariant() ?? string.Empty);
            if (usuario == null) return;

            var token = TokenHelper.Gerar();
            var redefinicao = new RedefinicaoSenha { UsuarioId = usuario.Id, TokenHash = TokenHelper.Hash(token) };
            await redefinicaoSenhaRepository.InserirAsync(redefinicao);

            //O e-mail sai pela fila, como o convite
            var link = $"{(configuration["App:UrlDoFront"] ?? "http://localhost:3000").TrimEnd('/')}/redefinir-senha/{token}";
            filaDeTarefas.Enqueue<EnviarRedefinicaoSenhaTarefa>(tarefa => tarefa.ExecutarAsync(redefinicao.Id, link));
        }

        //Método para gravar a senha nova com o token do link
        public async Task RedefinirSenha(string token, string senha)
        {
            var tokenHash = TokenHelper.Hash(token ?? string.Empty);

            await transacao.ExecutarAsync(async () =>
            {
                #region Travar o pedido: o mesmo link usado duas vezes ao mesmo tempo vale uma

                await redefinicaoSenhaRepository.TravarPorTokenHashAsync(tokenHash);

                var redefinicao = await redefinicaoSenhaRepository.ObterPorTokenHashAsync(tokenHash)
                    ?? throw new ApplicationException(RedefinicaoSenha.Invalido);

                var agora = DateTime.UtcNow;
                redefinicao.Usar(agora); //vencido ou já usado: "Link inválido ou expirado."

                #endregion

                #region Validar a senha nova com as mesmas regras do cadastro

                var usuario = redefinicao.Usuario!;
                usuario.Senha = senha ?? string.Empty;

                var erros = new UsuarioValidator().Validate(usuario).Errors;
                if (erros.Count > 0) throw new ValidationException(erros);

                usuario.Senha = SenhaHelper.GerarHash(usuario.Senha);

                #endregion

                #region Os outros links do mesmo usuário param de valer

                foreach (var outra in await redefinicaoSenhaRepository.ObterPendentesDoUsuarioAsync(usuario.Id))
                {
                    outra.UsadoEm = agora;
                }

                await redefinicaoSenhaRepository.AtualizarAsync(redefinicao); //grava a senha e os links juntos

                #endregion
            });
        }
    }
}
