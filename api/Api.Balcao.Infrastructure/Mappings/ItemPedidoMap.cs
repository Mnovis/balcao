using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class ItemPedidoMap : IEntityTypeConfiguration<ItemPedido>
    {
        public void Configure(EntityTypeBuilder<ItemPedido> builder)
        {
            builder.ToTable("ITENS_PEDIDO");

            builder.HasKey(i => i.Id);

            builder.Property(i => i.Id).HasColumnName("ID");
            builder.Property(i => i.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(i => i.PedidoId).HasColumnName("PEDIDO_ID").IsRequired();
            builder.Property(i => i.ProdutoId).HasColumnName("PRODUTO_ID").IsRequired();
            builder.Property(i => i.Quantidade).HasColumnName("QUANTIDADE").HasPrecision(12, 3).IsRequired();
            //Preço do dia da venda, em numeric(12,2)
            builder.Property(i => i.PrecoUnitario).HasColumnName("PRECO_UNITARIO").HasPrecision(12, 2).IsRequired();

            builder.HasIndex(i => new { i.TenantId, i.PedidoId });

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(i => i.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Produto>()
                .WithMany()
                .HasForeignKey(i => i.ProdutoId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
