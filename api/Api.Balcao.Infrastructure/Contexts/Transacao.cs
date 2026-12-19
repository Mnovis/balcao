using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Infrastructure.Contexts
{
    /// <summary>
    /// Transação do banco em volta de várias gravações. Se a ação lançar erro,
    /// o "using" desfaz tudo (rollback); só o CommitAsync grava de verdade.
    /// </summary>
    public class Transacao(DataContext dataContext) : ITransacao
    {
        public async Task ExecutarAsync(Func<Task> acao)
        {
            await using var transacao = await dataContext.Database.BeginTransactionAsync();

            await acao();

            await transacao.CommitAsync();
        }
    }
}
