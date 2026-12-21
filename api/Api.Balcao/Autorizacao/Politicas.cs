using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Api.Balcao.Autorizacao
{
    /// <summary>
    /// Quem pode o quê, num lugar só. O endpoint declara a policy com [Authorize(Policy = ...)]
    /// e esta classe diz quais papéis passam em cada uma (tabela de papéis do plano).
    /// </summary>
    public static class Politicas
    {
        //Cadastrar e editar produtos e lançar movimentos. O Atendente só consulta.
        public const string PodeEditarEstoque = "PodeEditarEstoque";

        //Convidar pessoas, ver a equipe e remover quem saiu: Dono e Gerente
        public const string PodeGerenciarEquipe = "PodeGerenciarEquipe";

        //Cadastrar, editar e desativar os recursos da agenda. O Atendente só marca horários.
        public const string PodeEditarRecursos = "PodeEditarRecursos";

        //Lançar, editar, excluir e dar baixa no financeiro. O Atendente só consulta.
        public const string PodeEditarFinanceiro = "PodeEditarFinanceiro";

        //Ver o painel e os relatórios: Dono e Gerente
        public const string PodeVerRelatorios = "PodeVerRelatorios";

        //Ver o plano, assinar o Pro e gerenciar a assinatura: só o Dono
        public const string PodeGerenciarPlano = "PodeGerenciarPlano";

        //Ligar e desligar módulos: só o Dono
        public const string PodeGerenciarModulos = "PodeGerenciarModulos";

        //Ver todas as empresas da plataforma: só o administrador (token sem empresa, com "admin")
        public const string AdministradorDaPlataforma = "AdministradorDaPlataforma";

        public static void AdicionarPoliticas(this IServiceCollection services)
        {
            services.AddAuthorizationBuilder()
                //[Authorize] sem policy exige empresa no token: o token do administrador não abre telas de empresa
                .SetDefaultPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireClaim("tenantId").Build())
                .AddPolicy(AdministradorDaPlataforma, policy => policy.RequireClaim("admin", "true"))
                .AddPolicy(PodeEditarEstoque, policy => policy.RequireRole(Perfil.Dono, Perfil.Gerente))
                .AddPolicy(PodeGerenciarEquipe, policy => policy.RequireRole(Perfil.Dono, Perfil.Gerente))
                .AddPolicy(PodeEditarRecursos, policy => policy.RequireRole(Perfil.Dono, Perfil.Gerente))
                .AddPolicy(PodeEditarFinanceiro, policy => policy.RequireRole(Perfil.Dono, Perfil.Gerente))
                .AddPolicy(PodeVerRelatorios, policy => policy.RequireRole(Perfil.Dono, Perfil.Gerente))
                .AddPolicy(PodeGerenciarPlano, policy => policy.RequireRole(Perfil.Dono))
                .AddPolicy(PodeGerenciarModulos, policy => policy.RequireRole(Perfil.Dono));
        }

        /// <summary>
        /// Roda depois que a assinatura e a validade do token foram conferidas. O token vale 1 hora,
        /// mas quem foi removido da equipe (ou mudou de papel) precisa perder o acesso na hora:
        /// por isso a API confere no banco se o vínculo do token ainda existe com o mesmo papel.
        /// </summary>
        public static async Task ConferirVinculoAsync(TokenValidatedContext context)
        {
            var token = (JsonWebToken)context.SecurityToken;

            //Administrador da plataforma: confere no banco se ainda é
            if (token.TryGetPayloadValue<string>("admin", out var admin) && admin == "true")
            {
                var usuario = Guid.TryParse(token.Subject, out var adminId)
                    ? await context.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>().ObterPorIdAsync(adminId)
                    : null;
                if (usuario is not { AdministradorPlataforma: true }) context.Fail("Acesso de administrador removido. Entre de novo.");
                return;
            }

            var valido = Guid.TryParse(token.Subject, out var usuarioId)
                && token.TryGetPayloadValue<string>("tenantId", out var tenant) && Guid.TryParse(tenant, out var empresaId)
                && token.TryGetPayloadValue<string>("role", out var perfil)
                && await context.HttpContext.RequestServices.GetRequiredService<IVinculoRepository>()
                    .ExisteAsync(usuarioId, empresaId, perfil);

            if (!valido)
            {
                context.Fail("O acesso a esta empresa foi removido. Entre de novo."); //vira 401
            }
        }
    }
}
