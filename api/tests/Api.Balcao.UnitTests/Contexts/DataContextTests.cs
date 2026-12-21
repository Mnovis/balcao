using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.UnitTests.Contexts
{
    public class DataContextTests
    {
        private class SemEmpresa : ITenantAtual
        {
            public Guid? TenantId => null;
            public Guid? UsuarioId => null;
        }

        /// <summary>
        /// Protege contra o erro mais perigoso do multiempresa: criar uma tabela de negócio nova
        /// e esquecer o filtro, deixando uma empresa ver os dados da outra.
        /// </summary>
        [Fact]
        public void TodaEntidadeComTenantIdTemFiltroGlobal()
        {
            //Só monta o modelo do EF: não conecta no banco
            var options = new DbContextOptionsBuilder<DataContext>()
                .UseNpgsql("Host=localhost")
                .Options;
            using var dataContext = new DataContext(options, new SemEmpresa());

            var entidadesSemFiltro = dataContext.Model.GetEntityTypes()
                .Where(t => t.FindProperty("TenantId") is not null)
                .Where(t => t.GetDeclaredQueryFilters().Count == 0)
                .Select(t => t.ClrType.Name);

            entidadesSemFiltro.Should().BeEmpty();
        }
    }
}
