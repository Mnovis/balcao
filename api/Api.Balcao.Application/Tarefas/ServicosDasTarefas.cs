using Api.Balcao.Application.Interfaces;
using Api.Balcao.Application.Services;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Api.Balcao.Infrastructure.Repositories;
using Api.Balcao.Infrastructure.Services;
using Hangfire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Balcao.Application.Tarefas
{
    /// <summary>
    /// Tudo o que as tarefas da fila usam, registrado num lugar só: o worker e os testes
    /// das tarefas montam os mesmos serviços. O envio de e-mail e o Hangfire ficam de fora,
    /// porque cada um registra o seu (Mailpit no worker, caixa falsa nos testes).
    /// </summary>
    public static class ServicosDasTarefas
    {
        public static IServiceCollection AdicionarServicosDasTarefas(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<DataContext>(options => options.UseNpgsql(connectionString));

            //Sem token: a tarefa escolhe a empresa do escopo
            services.AddScoped<TenantEscolhido>();
            services.AddScoped<ITenantAtual>(sp => sp.GetRequiredService<TenantEscolhido>());
            services.AddScoped<IEscolherEmpresa>(sp => sp.GetRequiredService<TenantEscolhido>());

            services.AddScoped<IConviteRepository, ConviteRepository>();
            services.AddScoped<IRedefinicaoSenhaRepository, RedefinicaoSenhaRepository>();
            services.AddScoped<IEmpresaRepository, EmpresaRepository>();
            services.AddScoped<IModuloAtivoRepository, ModuloAtivoRepository>();
            services.AddScoped<IProdutoRepository, ProdutoRepository>();
            services.AddScoped<IMovimentoEstoqueRepository, MovimentoEstoqueRepository>();
            services.AddScoped<IVinculoRepository, VinculoRepository>();
            services.AddScoped<IAgendamentoRepository, AgendamentoRepository>();
            services.AddScoped<ILancamentoRepository, LancamentoRepository>();
            services.AddScoped<IMensalidadeRepository, MensalidadeRepository>();
            services.AddScoped<IClienteRepository, ClienteRepository>();
            services.AddScoped<IProdutoService, ProdutoService>();
            services.AddScoped<IMensalidadeService, MensalidadeService>();
            services.AddScoped<IRelatorioRepository, RelatorioRepository>();
            services.AddScoped<IRelatorioService, RelatorioService>();
            services.AddMemoryCache(); //o RelatorioService guarda o painel; no worker, só a tarefa usa

            return services;
        }

        /// <summary>
        /// Um container só das tarefas, igual ao do worker, para o Hangfire rodar dentro da API (no ar, sem worker).
        /// Fica separado do container da API porque lá a empresa vem do token, e aqui a tarefa escolhe a empresa.
        /// </summary>
        public static ServiceProvider MontarParaRodarNaApi(IServiceProvider api, string connectionString) =>
            new ServiceCollection()
                .AdicionarServicosDasTarefas(connectionString)
                .AddScoped<IEmailService, EmailService>()
                .AddSingleton(api.GetRequiredService<IConfiguration>())
                .AddSingleton(api.GetRequiredService<ILoggerFactory>())
                .AddLogging()
                .AddSingleton(api.GetRequiredService<IBackgroundJobClient>())
                .BuildServiceProvider();
    }
}
