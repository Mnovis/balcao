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

        public Guid Id { get; set; } = Guid.NewGuid();
        public string Nome { get; set; } = string.Empty;

        #region Relacionamentos

        public List<Vinculo>? Vinculos { get; set; }

        #endregion
    }
}
