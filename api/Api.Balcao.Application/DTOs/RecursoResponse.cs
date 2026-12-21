namespace Api.Balcao.Application.DTOs
{
    public record RecursoResponse(
            Guid id,
            string nome,
            string tipo,
            bool ativo,
            DateTime dataCadastro
        );
}
