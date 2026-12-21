using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class ClienteMap : IEntityTypeConfiguration<Cliente>
    {
        public void Configure(EntityTypeBuilder<Cliente> builder)
        {
            builder.ToTable("CLIENTES");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.Id).HasColumnName("ID");
            builder.Property(c => c.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(c => c.Nome).HasColumnName("NOME").HasMaxLength(150).IsRequired();
            builder.Property(c => c.Telefone).HasColumnName("TELEFONE").HasMaxLength(20);
            builder.Property(c => c.Email).HasColumnName("EMAIL").HasMaxLength(150);
            builder.Property(c => c.Observacoes).HasColumnName("OBSERVACOES").HasMaxLength(1000);
            builder.Property(c => c.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            //Toda consulta filtra por empresa, então o índice começa pelo TENANT_ID
            builder.HasIndex(c => new { c.TenantId, c.Nome });

            //Clientes novos do painel: cadastros da empresa num período
            builder.HasIndex(c => new { c.TenantId, c.DataCadastro });

            //TENANT_ID aponta para a empresa dona do cliente
            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(c => c.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
