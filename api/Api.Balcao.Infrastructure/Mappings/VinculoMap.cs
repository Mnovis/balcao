using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class VinculoMap : IEntityTypeConfiguration<Vinculo>
    {
        public void Configure(EntityTypeBuilder<Vinculo> builder)
        {
            builder.ToTable("VINCULOS");

            builder.HasKey(v => v.Id);

            builder.Property(v => v.Id).HasColumnName("ID");
            builder.Property(v => v.UsuarioId).HasColumnName("USUARIO_ID").IsRequired();
            builder.Property(v => v.EmpresaId).HasColumnName("EMPRESA_ID").IsRequired();
            builder.Property(v => v.PerfilId).HasColumnName("PERFIL_ID").IsRequired();
            builder.Property(v => v.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            //A mesma pessoa só tem um vínculo com cada empresa
            builder.HasIndex(v => new { v.UsuarioId, v.EmpresaId }).IsUnique();

            builder.HasOne(v => v.Usuario)
                .WithMany(u => u.Vinculos)
                .HasForeignKey(v => v.UsuarioId);

            builder.HasOne(v => v.Empresa)
                .WithMany(e => e.Vinculos)
                .HasForeignKey(v => v.EmpresaId);

            builder.HasOne(v => v.Perfil)
                .WithMany(p => p.Vinculos)
                .HasForeignKey(v => v.PerfilId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
