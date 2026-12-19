namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Empresa cliente do Balcão (o "tenant"). Cada empresa só enxerga os próprios dados.
    /// </summary>
    public class Empresa
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Nome { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Segmento { get; set; } = string.Empty;
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        #region Relacionamentos

        public List<Vinculo>? Vinculos { get; set; }

        #endregion
    }
}
