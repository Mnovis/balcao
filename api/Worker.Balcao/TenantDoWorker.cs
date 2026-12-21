using Api.Balcao.Domain.Interfaces;

namespace Worker.Balcao
{
    /// <summary>
    /// O worker não tem login: não há empresa nem usuário no token. As tarefas leem o que precisam
    /// pelo id que a API mandou, e o DataContext recusa gravar registro novo sem empresa.
    /// </summary>
    public class TenantDoWorker : ITenantAtual
    {
        public Guid? TenantId => null;
        public Guid? UsuarioId => null;
    }
}
