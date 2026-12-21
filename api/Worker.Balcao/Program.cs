using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Api.Balcao.Infrastructure.Logs;
using Api.Balcao.Infrastructure.Services;
using Hangfire;
using Hangfire.PostgreSql;
using Worker.Balcao;

//Worker do Balcão: roda as tarefas que a API pôs na fila do Hangfire (como mandar e-mail),
//as tarefas repetidas (aviso de estoque baixo) e mostra o painel com cada tarefa.
var builder = WebApplication.CreateBuilder(args);

//Logs estruturados (Serilog), iguais aos da API
builder.Services.AdicionarLogs(builder.Configuration);

#region Injeções de dependência

//Mesmo banco da API: a fila do Hangfire fica no esquema "hangfire" do PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection (veja o appsettings.Development.example.json).");

//Repositórios e services que as tarefas usam, e o e-mail pelo Mailpit
builder.Services.AdicionarServicosDasTarefas(connectionString);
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

#region Tarefas repetidas

//Cria ou atualiza os agendamentos a cada subida do worker (o Hangfire guarda no banco)
var tarefasRepetidas = app.Services.GetRequiredService<IRecurringJobManager>();
var horarioDeBrasilia = new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo") };

tarefasRepetidas.AddOrUpdate<RotinaDoFinanceiroTarefa>(
    RotinaDoFinanceiroTarefa.Id, tarefa => tarefa.ExecutarAsync(), RotinaDoFinanceiroTarefa.Horario, horarioDeBrasilia);

tarefasRepetidas.AddOrUpdate<AvisoEstoqueBaixoTarefa>(
    AvisoEstoqueBaixoTarefa.Id, tarefa => tarefa.ExecutarAsync(), AvisoEstoqueBaixoTarefa.Horario, horarioDeBrasilia);

tarefasRepetidas.AddOrUpdate<ResumoSemanalTarefa>(
    ResumoSemanalTarefa.Id, tarefa => tarefa.ExecutarAsync(), ResumoSemanalTarefa.Horario, horarioDeBrasilia);

#endregion

//Painel do Hangfire na raiz: http://localhost:8081
app.MapHangfireDashboard("", new DashboardOptions
{
    DashboardTitle = "Fila do Balcão",
    Authorization = [new PainelSemLogin()]
});

app.MapHealthChecks("/api/health");

app.Run();
