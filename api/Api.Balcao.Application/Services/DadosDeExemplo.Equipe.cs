using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// Equipe de exemplo: a mesma Tijolo vista pelo Dono, pela Gerente e pelo Atendente,
    /// e uma pessoa que está em duas empresas (para mostrar a escolha no login).
    /// </summary>
    public partial class DadosDeExemplo
    {
        private record Pessoa(string Nome, string Email, (string DonoDaEmpresa, string Perfil)[] Vinculos);

        private static readonly Pessoa[] Equipes =
        [
            new("Marina Chapa", "gerente@tijolo.test", [("dono@tijolo.test", Perfil.Gerente)]),
            new("Diego Balcão", "atendente@tijolo.test", [("dono@tijolo.test", Perfil.Atendente)]),
            new("Caio Nível", "atendente@prumo.test", [("dono@prumo.test", Perfil.Atendente)]),
            new("Helena Contas", "contador@exemplo.test", [("dono@tijolo.test", Perfil.Gerente), ("dono@prumo.test", Perfil.Gerente)]),
        ];

        private async Task CriarEquipesAsync(string senha, Dictionary<string, CriarContaResponse> contas)
        {
            var perfis = await dataContext.Set<Perfil>().ToDictionaryAsync(p => p.Nome, p => p.Id);

            foreach (var pessoa in Equipes)
            {
                var usuario = new Usuario { Nome = pessoa.Nome, Email = pessoa.Email, Senha = SenhaHelper.GerarHash(senha) };
                usuario.Vinculos = pessoa.Vinculos
                    .Select(v => new Vinculo { Usuario = usuario, EmpresaId = contas[v.DonoDaEmpresa].empresaId, PerfilId = perfis[v.Perfil] })
                    .ToList();
                dataContext.Add(usuario);
            }

            //Um convite esperando resposta na Tijolo. O token não é guardado (só o hash),
            //então o link deste exemplo não é usado: serve para a tela de equipe mostrar o pendente.
            var tijolo = contas["dono@tijolo.test"];
            dataContext.Add(new Convite
            {
                TenantId = tijolo.empresaId, //sem login, o código do servidor informa a empresa
                Email = "novo.atendente@tijolo.test",
                PerfilId = perfis[Perfil.Atendente],
                TokenHash = TokenHelper.Hash(TokenHelper.Gerar()),
                ConvidadoPorId = tijolo.usuarioId
            });
        }
    }
}
