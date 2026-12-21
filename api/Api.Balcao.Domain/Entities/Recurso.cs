using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Quem ou o que a agenda reserva: profissional, sala ou imóvel. Não é apagado, é desativado,
    /// porque os horários antigos apontam para ele.
    /// </summary>
    public class Recurso
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona do recurso. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public string Nome { get; set; } = string.Empty;
        public TipoRecurso Tipo { get; set; }
        public bool Ativo { get; set; } = true;
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
    }
}
