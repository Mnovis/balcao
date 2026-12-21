namespace Api.Balcao.Domain.Models
{
    /// <summary>
    /// Uma linha da visão do administrador da plataforma: a empresa, o plano e o tamanho, sem dado de negócio.
    /// </summary>
    public record EmpresaNaPlataforma(
        Guid Id,
        string Nome,
        string Segmento,
        DateTime DataCadastro,
        string? Plano,
        string? Status,
        DateTime? ValidaAte,
        int Pessoas,
        int ModulosLigados);
}
