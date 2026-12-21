using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;
using FluentValidation.Results;
using Hangfire;
using Microsoft.Extensions.Configuration;

namespace Api.Balcao.Application.Services
{
    public class ConviteService(
        IConviteRepository conviteRepository,
        IUsuarioRepository usuarioRepository,
        IVinculoRepository vinculoRepository,
        IPerfilRepository perfilRepository,
        ITransacao transacao,
        ITenantAtual tenantAtual,
        IUsuarioService usuarioService,
        IBackgroundJobClient filaDeTarefas,
        IConfiguration configuration) : IConviteService
    {
        //Método para convidar alguém para a equipe da empresa logada
        public async Task<ConviteResponse> Convidar(ConvidarRequest request)
        {
            #region Montar o convite com um token novo

            var token = TokenHelper.Gerar();

            var convite = new Convite
            {
                Email = request.email?.Trim().ToLowerInvariant() ?? string.Empty,
                TokenHash = TokenHelper.Hash(token),
                ConvidadoPorId = tenantAtual.UsuarioId!.Value
            };

            #endregion

            #region Verificar se os dados passam nas validações (FLUENT VALIDATION)

            var erros = new ConviteValidator().Validate(convite).Errors;

            //Por convite entram só Gerente e Atendente: o Dono é quem criou a conta
            var perfil = Perfil.Convidaveis.FirstOrDefault(p => p.Equals(request.perfil?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (perfil == null)
            {
                erros.Add(new ValidationFailure("perfil", "Escolha o papel: Gerente ou Atendente."));
            }

            if (erros.Count > 0)
            {
                throw new ValidationException(erros);
            }

            #endregion

            #region Verificar se a pessoa já está na equipe

            var usuario = await usuarioRepository.ObterPorEmailAsync(convite.Email);
            if (usuario?.Vinculos?.Any(v => v.EmpresaId == tenantAtual.TenantId) == true)
            {
                throw new ConflitoException("Esta pessoa já faz parte da equipe.");
            }

            #endregion

            #region Cancelar convites anteriores do mesmo email e gravar o novo

            //Só um link vale por vez para cada email
            var agora = DateTime.UtcNow;
            foreach (var anterior in await conviteRepository.ObterPendentesAsync(convite.Email))
            {
                anterior.Cancelar(agora);
            }

            convite.PerfilId = (await perfilRepository.ObterPorNomeAsync(perfil!))!.Id;
            await conviteRepository.InserirAsync(convite); //grava os cancelamentos junto

            #endregion

            #region Pôr o e-mail na fila: a resposta não espera o envio

            //O link leva o token em texto: ele fica nos dados da tarefa até o envio.
            //O Hangfire apaga as tarefas concluídas depois de 1 dia.
            var link = $"{UrlDoFront()}/convite/{token}";
            filaDeTarefas.Enqueue<EnviarConviteTarefa>(tarefa => tarefa.ExecutarAsync(convite.Id, link));

            #endregion

            return Response(convite, perfil!);
        }

        //Método para cancelar um convite ainda pendente da empresa logada
        public async Task<ConviteResponse> CancelarConvite(Guid id)
        {
            var convite = await conviteRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Convite não encontrado.");

            convite.Cancelar(DateTime.UtcNow);
            await conviteRepository.AtualizarAsync(convite);

            return Response(convite, convite.Perfil!.Nome);
        }

        //Método para mostrar o convite na página do link (sem login)
        public async Task<ConvitePublicoResponse> ObterConvite(string token)
        {
            var convite = await conviteRepository.ObterPorTokenHashAsync(TokenHelper.Hash(token ?? string.Empty));

            if (convite == null || !convite.Pendente(DateTime.UtcNow))
            {
                throw new ApplicationException(Convite.Invalido);
            }

            var contaExistente = await usuarioRepository.ObterPorEmailAsync(convite.Email) != null;

            return new ConvitePublicoResponse(
                convite.Empresa!.Nome, convite.Perfil!.Nome, convite.Email, contaExistente, convite.ExpiraEm);
        }

        //Método para aceitar o convite: cria a conta (ou confere a senha de quem já tem) e entra na empresa
        public async Task<AutenticarUsuarioResponse> AceitarConvite(string token, AceitarConviteRequest request)
        {
            var tokenHash = TokenHelper.Hash(token ?? string.Empty);
            Guid usuarioId = Guid.Empty, empresaId = Guid.Empty;

            await transacao.ExecutarAsync(async () =>
            {
                #region Travar o convite: dois aceites ao mesmo tempo, só um passa

                await conviteRepository.TravarPorTokenHashAsync(tokenHash);

                //Lido depois da trava, então enxerga o aceite de quem chegou primeiro
                var convite = await conviteRepository.ObterPorTokenHashAsync(tokenHash);
                if (convite == null) throw new ApplicationException(Convite.Invalido);

                convite.Aceitar(DateTime.UtcNow); //vencido, cancelado ou já usado: "Convite inválido ou expirado."

                #endregion

                var usuario = await usuarioRepository.ObterPorEmailAsync(convite.Email);

                if (usuario == null)
                {
                    #region Pessoa nova: cria a conta já com o vínculo

                    usuario = new Usuario
                    {
                        Nome = request.nome?.Trim() ?? string.Empty,
                        Email = convite.Email,
                        Senha = request.senha ?? string.Empty
                    };

                    var erros = new UsuarioValidator().Validate(usuario).Errors;
                    if (erros.Count > 0) throw new ValidationException(erros);

                    usuario.Senha = SenhaHelper.GerarHash(usuario.Senha);
                    usuario.Vinculos = [new Vinculo { Usuario = usuario, EmpresaId = convite.TenantId, PerfilId = convite.PerfilId }];

                    await usuarioRepository.InserirAsync(usuario); //grava também o aceite do convite

                    #endregion
                }
                else
                {
                    #region Pessoa que já tem conta: confirma com a senha dela

                    if (!SenhaHelper.Verificar(request.senha ?? string.Empty, usuario.Senha))
                    {
                        throw new UnauthorizedAccessException("Senha incorreta. Use a senha da sua conta no Balcão.");
                    }

                    if (usuario.Vinculos!.Any(v => v.EmpresaId == convite.TenantId))
                    {
                        throw new ConflitoException("Você já faz parte desta empresa.");
                    }

                    await vinculoRepository.InserirAsync(
                        new Vinculo { UsuarioId = usuario.Id, EmpresaId = convite.TenantId, PerfilId = convite.PerfilId });

                    #endregion
                }

                usuarioId = usuario.Id;
                empresaId = convite.TenantId;
            });

            //Já entra logado na empresa do convite
            return await usuarioService.EntrarNaEmpresa(usuarioId, empresaId);
        }

        private string UrlDoFront() => (configuration["App:UrlDoFront"] ?? "http://localhost:3000").TrimEnd('/');

        private static ConviteResponse Response(Convite convite, string perfil) =>
            new(convite.Id, convite.Email, perfil, convite.DataCadastro, convite.ExpiraEm);
    }
}
