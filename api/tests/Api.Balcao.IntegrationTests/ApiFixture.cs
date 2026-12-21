using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Hangfire;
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

            builder.ConfigureTestServices(services =>
            {
                //Liga os controllers que só existem nos testes (ex.: ModuloDeTesteController)
                services.AddControllers().AddApplicationPart(typeof(ApiFixture).Assembly);

                //E-mails caem numa caixa em memória e as tarefas da fila rodam na hora
                services.AddSingleton<CaixaDeEmailFalsa>();
                services.AddSingleton<IEmailService>(sp => sp.GetRequiredService<CaixaDeEmailFalsa>());
                services.AddSingleton<FilaNaHora>();
                services.AddSingleton<IBackgroundJobClient>(sp => sp.GetRequiredService<FilaNaHora>());

                //Stripe falso: nada sai para a internet, e o CI não precisa de chave
                services.AddSingleton<StripeFalso>();
                services.AddSingleton<IPagamentos>(sp => sp.GetRequiredService<StripeFalso>());

                //Os logs também ficam numa caixa em memória, para o teste ler
                services.AddSingleton<LogsEmMemoria>();
                services.AddSingleton<Serilog.Core.ILogEventSink>(sp => sp.GetRequiredService<LogsEmMemoria>());
            });
        }

        public CaixaDeEmailFalsa Emails => Services.GetRequiredService<CaixaDeEmailFalsa>();

        public FilaNaHora Fila => Services.GetRequiredService<FilaNaHora>();

        public StripeFalso Stripe => Services.GetRequiredService<StripeFalso>();

        public LogsEmMemoria Logs => Services.GetRequiredService<LogsEmMemoria>();

        //Para os testes das tarefas do worker, que montam os próprios serviços sobre o mesmo banco
        public string ConnectionString => _postgres.GetConnectionString();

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
