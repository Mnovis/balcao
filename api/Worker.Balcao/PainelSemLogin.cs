using Hangfire.Dashboard;

namespace Worker.Balcao
{
    /// <summary>
    /// Libera o painel do Hangfire sem login. No docker compose a porta do painel só abre para o
    /// próprio computador (127.0.0.1), então ninguém de fora acessa.
    /// ponytail: antes de ir para o ar (etapa 8), o painel precisa de login de administrador.
    /// </summary>
    public class PainelSemLogin : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context) => true;
    }
}
