using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class EmpresaMap : IEntityTypeConfiguration<Empresa>
    {
        public void Configure(EntityTypeBuilder<Empresa> builder)
        {
            builder.ToTable("EMPRESAS");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.Id).HasColumnName("ID");
            builder.Property(e => e.Nome).HasColumnName("NOME").HasMaxLength(150).IsRequired();
            builder.Property(e => e.Slug).HasColumnName("SLUG").HasMaxLength(60).IsRequired();
            builder.Property(e => e.Segmento).HasColumnName("SEGMENTO").HasMaxLength(50).IsRequired();
            builder.Property(e => e.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            builder.HasIndex(e => e.Slug).IsUnique();
        }
    }
}
