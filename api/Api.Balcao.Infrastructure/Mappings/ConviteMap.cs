using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class ConviteMap : IEntityTypeConfiguration<Convite>
    {
        public void Configure(EntityTypeBuilder<Convite> builder)
        {
            builder.ToTable("CONVITES");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.Id).HasColumnName("ID");
            builder.Property(c => c.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(c => c.Email).HasColumnName("EMAIL").HasMaxLength(150).IsRequired();
            builder.Property(c => c.PerfilId).HasColumnName("PERFIL_ID").IsRequired();
            //SHA-256 em hexadecimal: 64 caracteres
            builder.Property(c => c.TokenHash).HasColumnName("TOKEN_HASH").HasMaxLength(64).IsRequired();
            builder.Property(c => c.ConvidadoPorId).HasColumnName("CONVIDADO_POR_ID").IsRequired();
            builder.Property(c => c.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();
            builder.Property(c => c.ExpiraEm).HasColumnName("EXPIRA_EM").IsRequired();
            builder.Property(c => c.AceitoEm).HasColumnName("ACEITO_EM");
            builder.Property(c => c.CanceladoEm).HasColumnName("CANCELADO_EM");
            builder.Property(c => c.EmailEnviadoEm).HasColumnName("EMAIL_ENVIADO_EM");

            //O link é achado pelo hash do token
            builder.HasIndex(c => c.TokenHash).IsUnique();
            builder.HasIndex(c => new { c.TenantId, c.Email });

            builder.HasOne(c => c.Empresa)
                .WithMany()
                .HasForeignKey(c => c.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Perfil)
                .WithMany()
                .HasForeignKey(c => c.PerfilId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.ConvidadoPor)
                .WithMany()
                .HasForeignKey(c => c.ConvidadoPorId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
