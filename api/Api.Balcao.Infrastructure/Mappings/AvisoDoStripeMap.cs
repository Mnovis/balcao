using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class AvisoDoStripeMap : IEntityTypeConfiguration<AvisoDoStripe>
    {
        public void Configure(EntityTypeBuilder<AvisoDoStripe> builder)
        {
            builder.ToTable("EVENTOS_STRIPE");

            //A chave é o id do próprio Stripe: o mesmo aviso duas vezes bate na chave e não grava de novo
            builder.HasKey(a => a.Id);

            builder.Property(a => a.Id).HasColumnName("ID").HasMaxLength(100);
            builder.Property(a => a.Tipo).HasColumnName("TIPO").HasMaxLength(100).IsRequired();
            builder.Property(a => a.RecebidoEm).HasColumnName("RECEBIDO_EM").IsRequired();
        }
    }
}
