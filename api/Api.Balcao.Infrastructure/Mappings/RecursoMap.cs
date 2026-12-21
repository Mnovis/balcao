using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class RecursoMap : IEntityTypeConfiguration<Recurso>
    {
        public void Configure(EntityTypeBuilder<Recurso> builder)
        {
            builder.ToTable("RECURSOS");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.Id).HasColumnName("ID");
            builder.Property(r => r.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(r => r.Nome).HasColumnName("NOME").HasMaxLength(100).IsRequired();
            builder.Property(r => r.Tipo).HasColumnName("TIPO").HasConversion<string>().HasMaxLength(15).IsRequired();
            builder.Property(r => r.Ativo).HasColumnName("ATIVO").IsRequired();
            builder.Property(r => r.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            //Nome único dentro da empresa, para não ter dois "Prof. Marcos" na mesma agenda
            builder.HasIndex(r => new { r.TenantId, r.Nome }).IsUnique();

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(r => r.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
