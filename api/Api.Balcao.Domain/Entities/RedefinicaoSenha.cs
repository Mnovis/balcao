namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Pedido de "esqueci minha senha": um link de uso único que vale 1 hora. Como no convite,
    /// o banco guarda só o hash do token. É da plataforma (do usuário), não de uma empresa.
    /// </summary>
    public class RedefinicaoSenha
    {
        public const int HorasDeValidade = 1;

        public const string Invalido = "Link inválido ou expirado. Peça um novo em \"Esqueci minha senha\".";

        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UsuarioId { get; set; }
        public string TokenHash { get; set; } = string.Empty;
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
        public DateTime ExpiraEm { get; set; } = DateTime.UtcNow.AddHours(HorasDeValidade);
        public DateTime? UsadoEm { get; set; }

        /// <summary>
        /// Preenchido pelo worker depois que o e-mail sai. Se a tarefa rodar de novo, não manda outro.
        /// </summary>
        public DateTime? EmailEnviadoEm { get; set; }

        #region Relacionamentos

        public Usuario? Usuario { get; set; }

        #endregion

        public bool Pendente(DateTime agora) => UsadoEm == null && ExpiraEm > agora;

        public void Usar(DateTime agora)
        {
            if (!Pendente(agora)) throw new ApplicationException(Invalido);

            UsadoEm = agora;
        }
    }
}
