using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class UsuarioMap : IEntityTypeConfiguration<Usuario>
    {
        public void Configure(EntityTypeBuilder<Usuario> builder)
        {
            builder.ToTable("USUARIOS");

            builder.HasKey(u => u.Id);

            builder.Property(u => u.Id).HasColumnName("ID");
            builder.Property(u => u.Nome).HasColumnName("NOME").HasMaxLength(150).IsRequired();
            builder.Property(u => u.Email).HasColumnName("EMAIL").HasMaxLength(150).IsRequired();
            builder.Property(u => u.Senha).HasColumnName("SENHA").HasMaxLength(200).IsRequired();
            builder.Property(u => u.AdministradorPlataforma).HasColumnName("ADMINISTRADOR_PLATAFORMA").IsRequired();
            builder.Property(u => u.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            builder.HasIndex(u => u.Email).IsUnique();
        }
    }
}
