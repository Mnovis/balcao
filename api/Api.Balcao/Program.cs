using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Api.Balcao.Infrastructure.Repositories;
using Api.Balcao.Services;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

#region Injeções de dependência

//Banco de dados: a connection string fica no appsettings.Development.json (fora do Git)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection (veja o appsettings.Development.example.json).");
builder.Services.AddDbContext<DataContext>(options => options.UseNpgsql(connectionString));

//Empresa do usuário logado, lida do token
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantAtual, TenantAtual>();

//Repositórios
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IPerfilRepository, PerfilRepository>();

#endregion

//Registrar o serviço de HealthCheck do ASP.NET, conferindo também o banco
builder.Services.AddHealthChecks().AddDbContextCheck<DataContext>("banco");

var app = builder.Build();

//Documentação da API: o JSON do OpenAPI e a tela do Scalar.
//Fica fora do "if IsDevelopment" para funcionar também no Docker.
app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithTitle("API do Balcão");
    options.WithTheme(ScalarTheme.BluePlanet);
});

app.UseAuthorization();

app.MapControllers();

//Endpoint de HealthCheck: responde 200 quando a API e o banco estão de pé
app.MapHealthChecks("/api/health");

app.Run();
