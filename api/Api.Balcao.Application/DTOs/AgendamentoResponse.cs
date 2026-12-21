namespace Api.Balcao.Application.DTOs
{
    //Datas em UTC: o front converte para Brasília na tela
    public record AgendamentoResponse(
            Guid id,
            Guid clienteId,
            string clienteNome,
            Guid recursoId,
            string recursoNome,
            DateTime inicio,
            DateTime fim,
            string? observacoes,
            string status,
            DateTime dataCadastro
        );
}
