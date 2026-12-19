using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

//Registrar o serviço de HealthCheck do ASP.NET
builder.Services.AddHealthChecks();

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

//Endpoint de HealthCheck: responde 200 quando a API está de pé
app.MapHealthChecks("/api/health");

app.Run();
