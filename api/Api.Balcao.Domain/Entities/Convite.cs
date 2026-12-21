using Api.Balcao.Domain.Exceptions;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Convite para entrar na equipe de uma empresa. O link leva um token aleatório; o banco guarda
    /// só o hash dele, então quem lê o banco não consegue montar o link. Vale uma vez e por 7 dias.
    /// </summary>
    public class Convite
    {
        public const int DiasDeValidade = 7;

        //Mesma resposta para link errado, vencido, cancelado ou já usado: não dá pistas a quem tenta adivinhar
        public const string Invalido = "Convite inválido ou expirado.";

        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string Email { get; set; } = string.Empty;
        public Guid PerfilId { get; set; }
        public string TokenHash { get; set; } = string.Empty;
        public Guid ConvidadoPorId { get; set; }
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
        public DateTime ExpiraEm { get; set; } = DateTime.UtcNow.AddDays(DiasDeValidade);
        public DateTime? AceitoEm { get; set; }
        public DateTime? CanceladoEm { get; set; }

        /// <summary>
        /// Preenchido pelo worker depois que o e-mail sai. Se a tarefa rodar de novo, não manda outro.
        /// </summary>
        public DateTime? EmailEnviadoEm { get; set; }

        #region Relacionamentos

        public Empresa? Empresa { get; set; }
        public Perfil? Perfil { get; set; }
        public Usuario? ConvidadoPor { get; set; }

        #endregion

        public bool Pendente(DateTime agora) => AceitoEm == null && CanceladoEm == null && ExpiraEm > agora;

        public void Aceitar(DateTime agora)
        {
            if (!Pendente(agora)) throw new ApplicationException(Invalido);

            AceitoEm = agora;
        }

        public void Cancelar(DateTime agora)
        {
            if (!Pendente(agora)) throw new ConflitoException("Este convite já foi aceito, cancelado ou venceu.");

            CanceladoEm = agora;
        }
    }
}
