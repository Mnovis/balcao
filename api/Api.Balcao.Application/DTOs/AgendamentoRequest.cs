namespace Api.Balcao.Application.DTOs
{
    //Não tem TenantId nem status: a empresa vem do token, e o status muda pelos endpoints de concluir e cancelar.
    //Início e fim com fuso (ex.: 2026-12-22T14:00:00-03:00 ou ...Z): a API guarda o instante em UTC.
    public record AgendamentoRequest(
            Guid clienteId,
            Guid recursoId,
            DateTimeOffset inicio,
            DateTimeOffset fim,
            string? observacoes
        );
}
