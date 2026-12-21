namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Papel da pessoa dentro de uma empresa: Dono, Gerente ou Atendente.
    /// </summary>
    public class Perfil
    {
        public const string Dono = "Dono";
        public const string Gerente = "Gerente";
        public const string Atendente = "Atendente";

        //Não é papel de empresa: é quem cuida da plataforma (Usuario.AdministradorPlataforma). Só vai na resposta do login.
        public const string Administrador = "Administrador";

        /// <summary>
        /// Papéis que podem ser dados por convite. O Dono é quem criou a conta.
        /// </summary>
        public static readonly string[] Convidaveis = [Gerente, Atendente];

        public Guid Id { get; set; } = Guid.NewGuid();
        public string Nome { get; set; } = string.Empty;

        #region Relacionamentos

        public List<Vinculo>? Vinculos { get; set; }

        #endregion

        /// <summary>
        /// O Dono remove Gerentes e Atendentes; o Gerente remove só Atendentes; ninguém remove o Dono.
        /// Como ninguém remove alguém do próprio papel, ninguém remove a si mesmo.
        /// </summary>
        public static bool PodeRemover(string quemRemove, string removido)
        {
            return quemRemove switch
            {
                Dono => removido is Gerente or Atendente,
                Gerente => removido == Atendente,
                _ => false
            };
        }
    }
}
