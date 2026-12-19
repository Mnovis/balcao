using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class PedidoMap : IEntityTypeConfiguration<Pedido>
    {
        public void Configure(EntityTypeBuilder<Pedido> builder)
        {
            builder.ToTable("PEDIDOS");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Id).HasColumnName("ID");
            builder.Property(p => p.TenantId).HasColumnName("TENANT_ID").IsRequired();
            //Tipo e status gravados como texto ("Orcamento", "EmPreparo"), para o banco continuar legível
            builder.Property(p => p.Tipo).HasColumnName("TIPO").HasConversion<string>().HasMaxLength(15).IsRequired();
            builder.Property(p => p.Status).HasColumnName("STATUS").HasConversion<string>().HasMaxLength(15).IsRequired();
            builder.Property(p => p.ClienteId).HasColumnName("CLIENTE_ID");
            builder.Property(p => p.Observacoes).HasColumnName("OBSERVACOES").HasMaxLength(500);
            builder.Property(p => p.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();
            builder.Property(p => p.DataAtualizacao).HasColumnName("DATA_ATUALIZACAO").IsRequired();
            //Total não vira coluna: é sempre a soma dos itens, calculada no C#

            //A lista de pedidos é da empresa, do mais novo ao mais antigo
            builder.HasIndex(p => new { p.TenantId, p.DataCadastro });

            builder.HasMany(p => p.Itens)
                .WithOne()
                .HasForeignKey(i => i.PedidoId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(p => p.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Cliente>()
                .WithMany()
                .HasForeignKey(p => p.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
