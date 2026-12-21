using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class AssinaturaMap : IEntityTypeConfiguration<Assinatura>
    {
        public void Configure(EntityTypeBuilder<Assinatura> builder)
        {
            builder.ToTable("ASSINATURAS");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Id).HasColumnName("ID");
            builder.Property(a => a.TenantId).HasColumnName("TENANT_ID").IsRequired();
            //Gravados como texto ("Pro", "Ativa"), para o banco continuar legível
            builder.Property(a => a.Plano).HasColumnName("PLANO").HasConversion<string>().HasMaxLength(20).IsRequired();
            builder.Property(a => a.Status).HasColumnName("STATUS").HasConversion<string>().HasMaxLength(20).IsRequired();
            builder.Property(a => a.StripeCustomerId).HasColumnName("STRIPE_CUSTOMER_ID").HasMaxLength(100);
            builder.Property(a => a.StripeSubscriptionId).HasColumnName("STRIPE_SUBSCRIPTION_ID").HasMaxLength(100);
            builder.Property(a => a.ValidaAte).HasColumnName("VALIDA_ATE");
            builder.Property(a => a.DataAtualizacao).HasColumnName("DATA_ATUALIZACAO").IsRequired();

            //Uma assinatura por empresa, e uma assinatura do Stripe nunca em duas empresas
            builder.HasIndex(a => a.TenantId).IsUnique();
            builder.HasIndex(a => a.StripeSubscriptionId).IsUnique();

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(a => a.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
