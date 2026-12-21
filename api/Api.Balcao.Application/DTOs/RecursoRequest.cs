namespace Api.Balcao.Application.DTOs
{
    //Não tem TenantId: a empresa vem do token. Nem "ativo": para isso existem ativar e desativar.
    public record RecursoRequest(
            string nome,
            string tipo //Profissional, Sala ou Imovel
        );
}
