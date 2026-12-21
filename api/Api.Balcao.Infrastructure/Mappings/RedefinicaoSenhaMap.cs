using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class RedefinicaoSenhaMap : IEntityTypeConfiguration<RedefinicaoSenha>
    {
        public void Configure(EntityTypeBuilder<RedefinicaoSenha> builder)
        {
            builder.ToTable("REDEFINICOES_SENHA");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.Id).HasColumnName("ID");
            builder.Property(r => r.UsuarioId).HasColumnName("USUARIO_ID").IsRequired();
            //SHA-256 em hexadecimal: 64 caracteres
            builder.Property(r => r.TokenHash).HasColumnName("TOKEN_HASH").HasMaxLength(64).IsRequired();
            builder.Property(r => r.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();
            builder.Property(r => r.ExpiraEm).HasColumnName("EXPIRA_EM").IsRequired();
            builder.Property(r => r.UsadoEm).HasColumnName("USADO_EM");
            builder.Property(r => r.EmailEnviadoEm).HasColumnName("EMAIL_ENVIADO_EM");

            builder.HasIndex(r => r.TokenHash).IsUnique();

            builder.HasOne(r => r.Usuario)
                .WithMany()
                .HasForeignKey(r => r.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
