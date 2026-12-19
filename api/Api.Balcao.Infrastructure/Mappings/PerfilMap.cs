using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class PerfilMap : IEntityTypeConfiguration<Perfil>
    {
        public void Configure(EntityTypeBuilder<Perfil> builder)
        {
            builder.ToTable("PERFIS");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Id).HasColumnName("ID");
            builder.Property(p => p.Nome).HasColumnName("NOME").HasMaxLength(50).IsRequired();

            builder.HasIndex(p => p.Nome).IsUnique();

            //Os três perfis já nascem no banco, gravados pela migration
            builder.HasData(
                new Perfil { Id = Guid.Parse("8b2f6a3e-1c4d-4e5f-9a10-000000000001"), Nome = Perfil.Dono },
                new Perfil { Id = Guid.Parse("8b2f6a3e-1c4d-4e5f-9a10-000000000002"), Nome = Perfil.Gerente },
                new Perfil { Id = Guid.Parse("8b2f6a3e-1c4d-4e5f-9a10-000000000003"), Nome = Perfil.Atendente });
        }
    }
}
