using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Balcao.Infrastructure.Mappings
{
    public class LancamentoMap : IEntityTypeConfiguration<Lancamento>
    {
        public void Configure(EntityTypeBuilder<Lancamento> builder)
        {
            builder.ToTable("LANCAMENTOS");

            builder.HasKey(l => l.Id);

            builder.Property(l => l.Id).HasColumnName("ID");
            builder.Property(l => l.TenantId).HasColumnName("TENANT_ID").IsRequired();
            builder.Property(l => l.Tipo).HasColumnName("TIPO").HasConversion<string>().HasMaxLength(15).IsRequired();
            builder.Property(l => l.Descricao).HasColumnName("DESCRICAO").HasMaxLength(150).IsRequired();
            builder.Property(l => l.Categoria).HasColumnName("CATEGORIA").HasMaxLength(50).IsRequired();
            //Dinheiro em numeric(12,2), nunca float: float erra centavos
            builder.Property(l => l.Valor).HasColumnName("VALOR").HasPrecision(12, 2).IsRequired();
            //DateOnly vira "date" no PostgreSQL: um dia do calendário, sem hora nem fuso
            builder.Property(l => l.Vencimento).HasColumnName("VENCIMENTO").IsRequired();
            builder.Property(l => l.PagoEm).HasColumnName("PAGO_EM");
            builder.Property(l => l.ClienteId).HasColumnName("CLIENTE_ID");
            builder.Property(l => l.PedidoId).HasColumnName("PEDIDO_ID");
            builder.Property(l => l.MensalidadeId).HasColumnName("MENSALIDADE_ID");
            builder.Property(l => l.AvisoVencidoEnviadoEm).HasColumnName("AVISO_VENCIDO_ENVIADO_EM");
            builder.Property(l => l.DataCadastro).HasColumnName("DATA_CADASTRO").IsRequired();

            //O caixa do mês: empresa e vencimento, nessa ordem
            builder.HasIndex(l => new { l.TenantId, l.Vencimento });

            //O faturamento do painel: receitas pagas da empresa num período
            builder.HasIndex(l => new { l.TenantId, l.PagoEm });

            //Um pedido vira uma receita só, mesmo se o evento chegar duas vezes
            builder.HasIndex(l => l.PedidoId).IsUnique();

            //Uma mensalidade gera um lançamento por vencimento, mesmo com a tarefa rodando duas vezes
            builder.HasIndex(l => new { l.MensalidadeId, l.Vencimento }).IsUnique();

            builder.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(l => l.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(l => l.Cliente)
                .WithMany()
                .HasForeignKey(l => l.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Pedido>()
                .WithMany()
                .HasForeignKey(l => l.PedidoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Mensalidade>()
                .WithMany()
                .HasForeignKey(l => l.MensalidadeId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
