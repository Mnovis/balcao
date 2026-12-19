using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Situação de um módulo numa empresa. Sem linha, o módulo está ligado:
    /// a linha só aparece quando o Dono liga ou desliga o módulo pela primeira vez.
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
