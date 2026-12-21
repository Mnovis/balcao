using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class AgendamentoMap : IEntityTypeConfiguration<Agendamento>
    {
        public void Configure(EntityTypeBuilder<Agendamento> builder)
        {
            builder.ToTable("AGENDAMENTOS");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Id).HasColumnName("ID");
            builder.Property(a => a.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(a => a.ClienteId).HasColumnName("CLIENTE_ID").IsRequired();
            builder.Property(a => a.RecursoId).HasColumnName("RECURSO_ID").IsRequired();
            //timestamptz: o instante em UTC
            builder.Property(a => a.Inicio).HasColumnName("INICIO").IsRequired();
            builder.Property(a => a.Fim).HasColumnName("FIM").IsRequired();
            builder.Property(a => a.Observacoes).HasColumnName("OBSERVACOES").HasMaxLength(500);
            builder.Property(a => a.Status).HasColumnName("STATUS").HasConversion<string>().HasMaxLength(15).IsRequired();
            builder.Property(a => a.LembreteEnviadoEm).HasColumnName("LEMBRETE_ENVIADO_EM");
            builder.Property(a => a.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            //A semana de um recurso: empresa, recurso e início, nessa ordem
            builder.HasIndex(a => new { a.TenantId, a.RecursoId, a.Inicio });
            builder.HasIndex(a => new { a.TenantId, a.Inicio });
            //A trava contra horário repetido (exclusion constraint) fica na migration Agendamentos

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(a => a.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(a => a.Cliente)
                .WithMany()
                .HasForeignKey(a => a.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(a => a.Recurso)
                .WithMany()
                .HasForeignKey(a => a.RecursoId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
