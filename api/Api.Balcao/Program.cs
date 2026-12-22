using Api.Balcao.Application.Eventos;
using Api.Balcao.Domain.Eventos;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Autorizacao;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Application.Services;
using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Api.Balcao.Infrastructure.Logs;
using Api.Balcao.Infrastructure.Pagamentos;
using Api.Balcao.Infrastructure.Repositories;
using Api.Balcao.Services;
using Hangfire;
using Hangfire.AspNetCore;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

//Logs estruturados (Serilog): texto no computador, JSON no ar
builder.Services.AdicionarLogs(builder.Configuration);

//Campos que faltam no JSON chegam vazios e são validados pelo FluentValidation,
//com as mensagens em português, em vez da validação automática do ASP.NET
builder.Services.AddControllers(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
//Documentação OpenAPI com o botão de autenticação: cole o accessToken e o Scalar
//manda "Authorization: Bearer <token>" nas chamadas protegidas
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Cole o accessToken recebido em POST /api/v1/usuarios/autenticar"
        };
        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];

        return Task.CompletedTask;
    });
});

#region Injeções de dependência

//Banco de dados: a connection string fica no appsettings.Development.json (fora do Git)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection (veja o appsettings.Development.example.json).");
builder.Services.AddDbContext<DataContext>(options => options.UseNpgsql(connectionString));

//Empresa do usuário logado, lida do token
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantAtual, TenantAtual>();

//Services
builder.Services.AddScoped<IContaService, ContaService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IModuloService, ModuloService>();
builder.Services.AddScoped<IAssinaturaService, AssinaturaService>();
builder.Services.AddScoped<IAvisosDoStripeService, AvisosDoStripeService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IProdutoService, ProdutoService>();
builder.Services.AddScoped<IRecursoService, RecursoService>();
builder.Services.AddScoped<IAgendamentoService, AgendamentoService>();
builder.Services.AddScoped<ILancamentoService, LancamentoService>();
builder.Services.AddScoped<IMensalidadeService, MensalidadeService>();
builder.Services.AddScoped<IRelatorioService, RelatorioService>();
builder.Services.AddMemoryCache(); //cache do painel (IMemoryCache, já vem no ASP.NET Core)

//Eventos entre módulos: quem reage a cada evento se registra aqui
builder.Services.AddScoped<IEventos, PublicadorDeEventos>();
builder.Services.AddScoped<IReagirA<PedidoEntregue>, ReceitaDoPedido>();
builder.Services.AddScoped<IEstoqueService, EstoqueService>();
builder.Services.AddScoped<IPedidoService, PedidoService>();
builder.Services.AddScoped<IConviteService, ConviteService>();
builder.Services.AddScoped<IEquipeService, EquipeService>();
builder.Services.AddScoped<ISenhaService, SenhaService>();
builder.Services.AddScoped<DadosDeExemplo>();

//Demonstração no ar: os dados voltam aos exemplos toda madrugada
if (builder.Configuration.GetValue<bool>("Demo:Ativa"))
{
    builder.Services.AddHostedService<RenovacaoDaDemo>();
}

//Repositórios
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IPerfilRepository, PerfilRepository>();
builder.Services.AddScoped<IModuloAtivoRepository, ModuloAtivoRepository>();
builder.Services.AddScoped<IAssinaturaRepository, AssinaturaRepository>();
builder.Services.AddScoped<IProdutoRepository, ProdutoRepository>();
builder.Services.AddScoped<IRecursoRepository, RecursoRepository>();
builder.Services.AddScoped<IAgendamentoRepository, AgendamentoRepository>();
builder.Services.AddScoped<ILancamentoRepository, LancamentoRepository>();
builder.Services.AddScoped<IMensalidadeRepository, MensalidadeRepository>();
builder.Services.AddScoped<IRelatorioRepository, RelatorioRepository>();
builder.Services.AddScoped<IMovimentoEstoqueRepository, MovimentoEstoqueRepository>();
builder.Services.AddScoped<ITransacao, Transacao>();
builder.Services.AddScoped<IPedidoRepository, PedidoRepository>();
builder.Services.AddScoped<IVinculoRepository, VinculoRepository>();
builder.Services.AddScoped<IConviteRepository, ConviteRepository>();
builder.Services.AddScoped<IRedefinicaoSenhaRepository, RedefinicaoSenhaRepository>();

//Fila de tarefas (Hangfire) guardada no próprio PostgreSQL. A API põe tarefas na fila;
//quem roda é o worker (Worker.Balcao).
builder.Services.AddHangfire(config => config
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));

//No ar não há worker (o plano grátis do Render não tem): com Tarefas:RodarNaApi, a própria API roda as tarefas.
//Elas usam um container próprio, o mesmo do worker, porque escolhem a empresa em vez de ler do token.
var tarefasNaApi = builder.Configuration.GetValue<bool>("Tarefas:RodarNaApi");
if (tarefasNaApi)
{
    builder.Services.AddHangfireServer((servicos, opcoes) => opcoes.Activator = new AspNetCoreJobActivator(
        ServicosDasTarefas.MontarParaRodarNaApi(servicos, connectionString).GetRequiredService<IServiceScopeFactory>()));
}

#endregion

#region Autenticação JWT

//Chave, emissor e validade do token: a chave fica no appsettings.Development.json (fora do Git)
var jwtChave = builder.Configuration["Jwt:Chave"];
if (string.IsNullOrWhiteSpace(jwtChave) || jwtChave.Length < 32)
    throw new InvalidOperationException("Configure Jwt:Chave com pelo menos 32 caracteres (veja o appsettings.Development.example.json).");
var jwtEmissor = builder.Configuration["Jwt:Emissor"] ?? "Api.Balcao";
var jwtExpiracaoEmHoras = builder.Configuration.GetValue("Jwt:ExpiracaoEmHoras", 1);

builder.Services.AddSingleton(new JwtTokenHelper(jwtChave, jwtEmissor, jwtExpiracaoEmHoras));

//Stripe só em modo de teste: uma chave de produção (sk_live_) faria cobrança de verdade
if (builder.Configuration["Stripe:ChaveSecreta"]?.StartsWith("sk_live_") == true)
    throw new InvalidOperationException("Este projeto só usa o Stripe em modo de teste: configure uma chave sk_test_.");
builder.Services.AddSingleton<IPagamentos, StripePagamentos>();

//Validação do token recebido no cabeçalho Authorization: Bearer <token>
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtEmissor,
            ValidateAudience = false,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtChave)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.Zero
        };

        //Token válido, mas a pessoa saiu da empresa ou mudou de papel: 401 na hora
        options.Events = new JwtBearerEvents { OnTokenValidated = Politicas.ConferirVinculoAsync };
    });

//Policies por papel (Dono, Gerente, Atendente): a regra mora na classe Politicas
builder.Services.AdicionarPoliticas();

#endregion

//Registrar o serviço de HealthCheck do ASP.NET, conferindo também o banco
builder.Services.AddHealthChecks().AddDbContextCheck<DataContext>("banco");

var app = builder.Build();

//Os horários das tarefas repetidas, quando quem roda as tarefas é a API
if (tarefasNaApi)
{
    TarefasRepetidas.Agendar(app.Services.GetRequiredService<IRecurringJobManager>());
}

#region Banco na subida (ligado só no docker compose)

using (var scope = app.Services.CreateScope())
{
    //Cria ou atualiza as tabelas, como o "dotnet ef database update"
    if (app.Configuration.GetValue<bool>("Banco:AplicarMigrationsAoIniciar"))
    {
        await scope.ServiceProvider.GetRequiredService<DataContext>().Database.MigrateAsync();
    }

    //Empresas de exemplo do portfólio: só com o banco vazio; na demonstração (no ar), também quando têm mais de 20 horas.
    //Roda antes de a API aceitar chamadas: ninguém vê os dados sumirem no meio do uso.
    var demo = app.Configuration.GetValue<bool>("Demo:Ativa");
    if (demo || app.Configuration.GetValue<bool>("Banco:CriarDadosDeExemplo"))
    {
        var senha = app.Configuration["Banco:SenhaDosExemplos"]
            ?? throw new InvalidOperationException("Configure Banco:SenhaDosExemplos para criar os dados de exemplo.");
        var senhaDoAdmin = app.Configuration["Banco:SenhaDoAdmin"];
        var dadosDeExemplo = scope.ServiceProvider.GetRequiredService<DadosDeExemplo>();

        if (demo) await dadosDeExemplo.RenovarAsync(senha, senhaDoAdmin, DateTime.UtcNow);
        else await dadosDeExemplo.CriarAsync(senha, senhaDoAdmin);
    }
}

#endregion

//Uma linha de log por requisição (fica antes de tudo para medir o tempo inteiro e ver o status final)
app.UsarLogDasRequisicoes();

//Erro não previsto: registra no log e devolve 500 sem mostrar detalhes da exceção
app.UseExceptionHandler(appErro => appErro.Run(async context =>
{
    var falha = context.Features.Get<IExceptionHandlerFeature>();
    app.Logger.LogError(falha?.Error, "Erro não tratado em {Rota}", Logs.GuardarRota(context, falha?.Endpoint));

    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { mensagem = "Não foi possível concluir a operação. Tente novamente." });
}));

//Documentação da API: o JSON do OpenAPI e a tela do Scalar.
//Fica fora do "if IsDevelopment" para funcionar também no Docker.
app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithTitle("API do Balcão");
    options.WithTheme(ScalarTheme.BluePlanet);
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

//Endpoint de HealthCheck: responde 200 quando a API e o banco estão de pé
app.MapHealthChecks("/api/health");

//Qual commit está no ar: o deploy espera aqui o commit novo antes de publicar o front.
//O Render passa o commit na variável RENDER_GIT_COMMIT; fora dele, "local".
app.MapGet("/api/versao", () => new { commit = Environment.GetEnvironmentVariable("RENDER_GIT_COMMIT") ?? "local" });

app.Run();

//Deixa a classe Program visível para o WebApplicationFactory dos testes de integração
public partial class Program;
