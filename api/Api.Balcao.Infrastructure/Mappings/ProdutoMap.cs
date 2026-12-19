using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class ProdutoMap : IEntityTypeConfiguration<Produto>
    {
        public void Configure(EntityTypeBuilder<Produto> builder)
        {
            builder.ToTable("PRODUTOS");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Id).HasColumnName("ID");
            builder.Property(p => p.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(p => p.Nome).HasColumnName("NOME").HasMaxLength(150).IsRequired();
            builder.Property(p => p.Sku).HasColumnName("SKU").HasMaxLength(40);
            //Dinheiro em numeric(12,2), nunca float: float erra centavos
            builder.Property(p => p.Preco).HasColumnName("PRECO").HasPrecision(12, 2).IsRequired();
            builder.Property(p => p.Custo).HasColumnName("CUSTO").HasPrecision(12, 2);
            builder.Property(p => p.Unidade).HasColumnName("UNIDADE").HasMaxLength(10).IsRequired();
            builder.Property(p => p.EstoqueMinimo).HasColumnName("ESTOQUE_MINIMO").HasPrecision(12, 3).IsRequired();
            builder.Property(p => p.ControlaEstoque).HasColumnName("CONTROLA_ESTOQUE").IsRequired();
            builder.Property(p => p.Ativo).HasColumnName("ATIVO").IsRequired();
            builder.Property(p => p.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            //Toda consulta filtra por empresa, então os índices começam pelo TENANT_ID
            builder.HasIndex(p => new { p.TenantId, p.Nome });
            //SKU único dentro da empresa; produto sem SKU (nulo) não conflita com nenhum
            builder.HasIndex(p => new { p.TenantId, p.Sku }).IsUnique();

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(p => p.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
