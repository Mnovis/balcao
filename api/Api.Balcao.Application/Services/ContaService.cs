using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Api.Balcao.Application.Services
{
    public class ContaService(
        IUsuarioRepository usuarioRepository,
        IEmpresaRepository empresaRepository,
        IPerfilRepository perfilRepository,
        IModuloAtivoRepository moduloAtivoRepository,
        ITenantAtual tenantAtual,
        ITransacao transacao) : IContaService
    {
        //Método para criar a conta: empresa nova + usuário Dono
        public async Task<CriarContaResponse> CriarConta(CriarContaRequest request)
        {
            #region Recusar quem está logado (os registros da empresa nova iriam para a empresa do token)

            if (tenantAtual.TenantId is not null)
            {
                throw new ApplicationException("Saia da conta atual para criar outra empresa.");
            }

            #endregion

            #region Capturar os dados enviados na requisição (REQUEST)

            var empresa = new Empresa
            {
                Nome = request.nomeEmpresa?.Trim() ?? string.Empty,
                Segmento = request.segmento?.Trim() ?? string.Empty,
                Slug = GerarSlug(request.nomeEmpresa ?? string.Empty)
            };

            var usuario = new Usuario
            {
                Nome = request.nome?.Trim() ?? string.Empty,
                Email = request.email?.Trim().ToLowerInvariant() ?? string.Empty,
                Senha = request.senha ?? string.Empty
            };

            #endregion

            #region Verificar se os dados passam nas validações (FLUENT VALIDATION)

            var erros = new EmpresaValidator().Validate(empresa).Errors
                .Concat(new UsuarioValidator().Validate(usuario).Errors)
                .ToList();

            if (erros.Count > 0)
            {
                throw new ValidationException(erros);
            }

            #endregion

            #region Verificar se o email informado já está cadastrado

            if (await usuarioRepository.ObterPorEmailAsync(usuario.Email) != null)
            {
                throw new ApplicationException("O email informado já está cadastrado, tente outro.");
            }

            #endregion

            #region Garantir um slug único (tijolo, tijolo-2, tijolo-3...)

            var slugBase = empresa.Slug;
            for (var numero = 2; await empresaRepository.ExisteSlugAsync(empresa.Slug); numero++)
            {
                empresa.Slug = $"{slugBase}-{numero}";
            }

            #endregion

            #region Vincular o usuário à empresa com o perfil Dono

            var perfil = await perfilRepository.ObterPorNomeAsync(Perfil.Dono)
                ?? throw new InvalidOperationException("Perfil Dono não encontrado. Rode as migrations.");

            usuario.Vinculos = [new Vinculo { Usuario = usuario, Empresa = empresa, PerfilId = perfil.Id }];

            #endregion

            #region Criptografar a senha do usuário

            usuario.Senha = SenhaHelper.GerarHash(usuario.Senha);

            #endregion

            #region Salvar empresa, usuário, vínculo e módulos de uma vez (tudo ou nada)

            //ponytail: dois cadastros com o mesmo email no mesmo instante passam pela checagem acima
            //e o segundo cai no índice único (erro 500). Tratar como 409 se isso aparecer na prática.
            await transacao.ExecutarAsync(async () =>
            {
                await usuarioRepository.InserirAsync(usuario);

                //Plano Grátis: a empresa nasce com os módulos desligados, e o Dono escolhe os 2 na tela de Módulos
                await moduloAtivoRepository.InserirVariosAsync(Enum.GetValues<Modulo>()
                    .Select(modulo => new ModuloAtivo { TenantId = empresa.Id, Modulo = modulo, Ativo = false }));
            });

            #endregion

            #region Retornar a resposta (RESPONSE)

            return new CriarContaResponse(
                    "Conta criada com sucesso",
                    empresa.Id,
                    empresa.Nome,
                    empresa.Slug,
                    usuario.Id,
                    usuario.Nome,
                    usuario.Email,
                    perfil.Nome,
                    empresa.DataCadastro
                );

            #endregion
        }

        /// <summary>
        /// Nome curto para a URL: "Açaí & Cia." vira "acai-cia".
        /// </summary>
        public static string GerarSlug(string nome)
        {
            //Tira os acentos: "ç" vira "c", "á" vira "a"...
            var semAcento = new string(nome.Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray());

            //Tudo que não for letra ou número vira um hífen só
            var slug = Regex.Replace(semAcento.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');

            if (slug.Length > 50) slug = slug[..50].TrimEnd('-');

            return slug.Length > 0 ? slug : "empresa";
        }
    }
}
