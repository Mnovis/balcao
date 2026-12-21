using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Application.Eventos
{
    //Sem fila nem mensageria: os módulos moram na mesma API, então basta chamar quem reage
    public class PublicadorDeEventos(IServiceProvider serviceProvider) : IEventos
    {
        public async Task PublicarAsync<TEvento>(TEvento evento)
        {
            //A injeção de dependência entrega todos os registrados para IReagirA<TEvento> (ou uma lista vazia)
            var reacoes = serviceProvider.GetService(typeof(IEnumerable<IReagirA<TEvento>>)) as IEnumerable<IReagirA<TEvento>> ?? [];

            foreach (var reacao in reacoes)
            {
                await reacao.ReagirAsync(evento);
            }
        }
    }
}
