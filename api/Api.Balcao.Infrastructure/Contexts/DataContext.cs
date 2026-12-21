using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Contexts
{
    public class DataContext(DbContextOptions<DataContext> options, ITenantAtual tenantAtual)
        : DbContext(options)
    {
        //Empresa do usuário logado. O EF lê este valor a cada consulta, então cada requisição
        //enxerga só a própria empresa, mesmo com o DataContext sendo uma classe só.
        private Guid? TenantIdAtual => tenantAtual.TenantId;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(DataContext).Assembly);

            #region Filtros globais por empresa

            //Toda entidade de negócio (que tem TENANT_ID) precisa de uma linha aqui.
            //Um teste de unidade falha se alguma ficar de fora.
            modelBuilder.Entity<Cliente>().HasQueryFilter(c => c.TenantId == TenantIdAtual);
            modelBuilder.Entity<ModuloAtivo>().HasQueryFilter(m => m.TenantId == TenantIdAtual);
            modelBuilder.Entity<Assinatura>().HasQueryFilter(a => a.TenantId == TenantIdAtual);
            modelBuilder.Entity<Produto>().HasQueryFilter(p => p.TenantId == TenantIdAtual);
            modelBuilder.Entity<MovimentoEstoque>().HasQueryFilter(m => m.TenantId == TenantIdAtual);
            modelBuilder.Entity<Pedido>().HasQueryFilter(p => p.TenantId == TenantIdAtual);
            modelBuilder.Entity<ItemPedido>().HasQueryFilter(i => i.TenantId == TenantIdAtual);
            modelBuilder.Entity<Convite>().HasQueryFilter(c => c.TenantId == TenantIdAtual);
            modelBuilder.Entity<Recurso>().HasQueryFilter(r => r.TenantId == TenantIdAtual);
            modelBuilder.Entity<Agendamento>().HasQueryFilter(a => a.TenantId == TenantIdAtual);
            modelBuilder.Entity<Lancamento>().HasQueryFilter(l => l.TenantId == TenantIdAtual);
            modelBuilder.Entity<Mensalidade>().HasQueryFilter(m => m.TenantId == TenantIdAtual);

            #endregion
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            PreencherTenantId();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            PreencherTenantId();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Registro novo recebe o TenantId da empresa logada; registro alterado nunca troca de empresa.
        /// O valor vem do token, nunca do front. Sem token (dados de exemplo, tarefas em segundo plano),
        /// o código do servidor precisa informar o TenantId; se não informar, a gravação é recusada.
        /// </summary>
        private void PreencherTenantId()
        {
            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.Metadata.FindProperty("TenantId") is null) continue;

                if (entry.State == EntityState.Added)
                {
                    var tenantId = entry.Property("TenantId");

                    if (TenantIdAtual is not null)
                        tenantId.CurrentValue = TenantIdAtual; //com login, vale sempre a empresa do token
                    else if (tenantId.CurrentValue is not Guid valor || valor == Guid.Empty)
                        throw new InvalidOperationException("Não há empresa no token para gravar este registro.");
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Property("TenantId").IsModified = false;
                }
            }
        }
    }
}
