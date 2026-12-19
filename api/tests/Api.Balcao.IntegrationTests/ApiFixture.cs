using Api.Balcao.Infrastructure.Contexts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Sobe um PostgreSQL novo no Docker (Testcontainers) e a API inteira em memória (WebApplicationFactory).
    /// O banco nasce vazio, recebe as migrations e é destruído no fim: nada toca o banco do seu computador.
    /// </summary>
    public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            //Ambiente próprio, para não ler o appsettings.Development.json da máquina
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
            builder.UseSetting("Jwt:Chave", "chave-so-dos-testes-com-mais-de-32-caracteres");

            //Liga os controllers que só existem nos testes (ex.: ModuloDeTesteController)
            builder.ConfigureTestServices(services =>
                services.AddControllers().AddApplicationPart(typeof(ApiFixture).Assembly));
        }

        public async Task InitializeAsync()
        {
            await _postgres.StartAsync();

            //Cria as tabelas no banco descartável, como o "dotnet ef database update"
            using var scope = Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<DataContext>().Database.MigrateAsync();
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await base.DisposeAsync();
            await _postgres.DisposeAsync();
        }
    }

    //Todas as classes de teste com [Collection("Api")] dividem a mesma API e o mesmo banco
    [CollectionDefinition("Api")]
    public class ApiCollection : ICollectionFixture<ApiFixture>;
}
