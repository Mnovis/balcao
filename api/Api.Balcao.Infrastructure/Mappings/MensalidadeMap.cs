using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class MensalidadeMap : IEntityTypeConfiguration<Mensalidade>
    {
        public void Configure(EntityTypeBuilder<Mensalidade> builder)
        {
            builder.ToTable("MENSALIDADES");

            builder.HasKey(m => m.Id);

            builder.Property(m => m.Id).HasColumnName("ID");
            builder.Property(m => m.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(m => m.ClienteId).HasColumnName("CLIENTE_ID").IsRequired();
            builder.Property(m => m.Descricao).HasColumnName("DESCRICAO").HasMaxLength(100).IsRequired();
            builder.Property(m => m.Valor).HasColumnName("VALOR").HasPrecision(12, 2).IsRequired();
            builder.Property(m => m.DiaVencimento).HasColumnName("DIA_VENCIMENTO").IsRequired();
            builder.Property(m => m.Ativa).HasColumnName("ATIVA").IsRequired();
            builder.Property(m => m.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            builder.HasIndex(m => m.TenantId);

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(m => m.Cliente)
                .WithMany()
                .HasForeignKey(m => m.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
