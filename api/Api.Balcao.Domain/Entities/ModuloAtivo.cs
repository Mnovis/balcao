using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Situação de um módulo numa empresa, como o Dono deixou. A conta nova já nasce com uma linha desligada
    /// por módulo; nas empresas de antes dos planos, sem linha, o módulo está ligado.
    /// Ligado não basta: o plano decide se ele vale (Assinatura.ModulosQueValem).
    /// </summary>
    public class ModuloAtivo
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona da configuração. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public Modulo Modulo { get; set; }
        public bool Ativo { get; set; }
        public DateTime DataAtualizacao { get; set; } = DateTime.UtcNow;
    }
}
