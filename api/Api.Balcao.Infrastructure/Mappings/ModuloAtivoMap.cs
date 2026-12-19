using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class ModuloAtivoMap : IEntityTypeConfiguration<ModuloAtivo>
    {
        public void Configure(EntityTypeBuilder<ModuloAtivo> builder)
        {
            builder.ToTable("MODULOS_ATIVOS");

            builder.HasKey(m => m.Id);

            builder.Property(m => m.Id).HasColumnName("ID");
            builder.Property(m => m.TenantId).HasColumnName("TENANT_ID").IsRequired();
            //Gravado como texto ("Pedidos"), para o banco continuar legível
            builder.Property(m => m.Modulo).HasColumnName("MODULO").HasConversion<string>().HasMaxLength(30).IsRequired();
            builder.Property(m => m.Ativo).HasColumnName("ATIVO").IsRequired();
            builder.Property(m => m.DataAtualizacao).HasColumnName("DATA_ATUALIZACAO").IsRequired();

            //Uma linha por módulo em cada empresa
            builder.HasIndex(m => new { m.TenantId, m.Modulo }).IsUnique();

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
