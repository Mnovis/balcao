namespace Api.Balcao.Domain.Entities
{
    public class Usuario
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Recebe a senha digitada só para ser validada; o service troca pelo hash (PBKDF2 com salt)
        /// antes de gravar. O banco nunca guarda a senha em texto.
        /// </summary>
        public string Senha { get; set; } = string.Empty;

        /// <summary>
        /// Administrador da plataforma Balcão (não de uma empresa).
        /// </summary>
        public bool AdministradorPlataforma { get; set; }

        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        #region Relacionamentos

        public List<Vinculo>? Vinculos { get; set; }

        #endregion
    }
}
