namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Liga um usuário a uma empresa com um perfil. A mesma pessoa pode ser Dona numa empresa
    /// e Atendente em outra.
    /// </summary>
    public class Vinculo
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UsuarioId { get; set; }
        public Guid EmpresaId { get; set; }
        public Guid PerfilId { get; set; }
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        #region Relacionamentos

        public Usuario? Usuario { get; set; }
        public Empresa? Empresa { get; set; }
        public Perfil? Perfil { get; set; }

        #endregion
    }
}
