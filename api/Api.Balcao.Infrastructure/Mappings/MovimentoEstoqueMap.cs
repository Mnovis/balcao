using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class MovimentoEstoqueMap : IEntityTypeConfiguration<MovimentoEstoque>
    {
        public void Configure(EntityTypeBuilder<MovimentoEstoque> builder)
        {
            builder.ToTable("MOVIMENTOS_ESTOQUE");

            builder.HasKey(m => m.Id);

            builder.Property(m => m.Id).HasColumnName("ID");
            builder.Property(m => m.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(m => m.ProdutoId).HasColumnName("PRODUTO_ID").IsRequired();
            builder.Property(m => m.Tipo).HasColumnName("TIPO").HasConversion<string>().HasMaxLength(10).IsRequired();
            //3 casas: 1,5 kg de carne e 10 sacos de cimento cabem no mesmo campo
            builder.Property(m => m.Quantidade).HasColumnName("QUANTIDADE").HasPrecision(12, 3).IsRequired();
            builder.Property(m => m.Motivo).HasColumnName("MOTIVO").HasMaxLength(200);
            builder.Property(m => m.PedidoId).HasColumnName("PEDIDO_ID");
            builder.Property(m => m.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            //Saldo e histórico sempre buscam os movimentos de um produto da empresa
            builder.HasIndex(m => new { m.TenantId, m.ProdutoId, m.DataCadastro });

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Produto>()
                .WithMany()
                .HasForeignKey(m => m.ProdutoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Pedido>()
                .WithMany()
                .HasForeignKey(m => m.PedidoId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
