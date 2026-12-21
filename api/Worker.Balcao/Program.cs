using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Api.Balcao.Infrastructure.Repositories;
using Api.Balcao.Infrastructure.Services;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Worker.Balcao;

//Worker do Balcão: roda as tarefas que a API pôs na fila do Hangfire (como mandar e-mail)
//e mostra o painel com cada tarefa, o que falhou e as novas tentativas.
var builder = WebApplication.CreateBuilder(args);

#region Injeções de dependência

//Mesmo banco da API: a fila do Hangfire fica no esquema "hangfire" do PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection (veja o appsettings.Development.example.json).");
builder.Services.AddDbContext<DataContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<ITenantAtual, TenantDoWorker>();

//O que as tarefas usam
builder.Services.AddScoped<IConviteRepository, ConviteRepository>();
builder.Services.AddScoped<IRedefinicaoSenhaRepository, RedefinicaoSenhaRepository>();
builder.Services.AddScoped<IEmailService, EmailService>();

//Hangfire: a fila no PostgreSQL e o servidor que pega as tarefas e roda (com novas tentativas se falhar)
builder.Services.AddHangfire(config => config
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString),
        //Olha a fila a cada 3 segundos (o padrão é 15): o e-mail chega logo depois do clique
        new PostgreSqlStorageOptions { QueuePollInterval = TimeSpan.FromSeconds(3) }));
builder.Services.AddHangfireServer();

builder.Services.AddHealthChecks().AddDbContextCheck<DataContext>("banco");

#endregion

var app = builder.Build();

//Painel do Hangfire na raiz: http://localhost:8081
app.MapHangfireDashboard("", new DashboardOptions
{
    DashboardTitle = "Fila do Balcão",
    Authorization = [new PainelSemLogin()]
});

app.MapHealthChecks("/api/health");

app.Run();
