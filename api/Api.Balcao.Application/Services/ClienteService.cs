using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;

namespace Api.Balcao.Application.Services
{
    //Nenhum método aqui trata de empresa: o filtro global e o SaveChanges do DataContext cuidam disso.
    //Cliente de outra empresa simplesmente "não existe" para quem está logado.
    public class ClienteService(
        IClienteRepository clienteRepository,
        IPedidoRepository pedidoRepository,
        IAgendamentoRepository agendamentoRepository,
        ILancamentoRepository lancamentoRepository) : IClienteService
    {
        public async Task<ClienteResponse> CriarCliente(ClienteRequest request)
        {
            var cliente = new Cliente();
            PreencherCliente(cliente, request);
            Validar(cliente);

            await clienteRepository.InserirAsync(cliente);

            return ConverterParaResponse(cliente);
        }

        public async Task<ClienteResponse> AtualizarCliente(Guid id, ClienteRequest request)
        {
            var cliente = await ObterClienteOuErro(id);
            PreencherCliente(cliente, request);
            Validar(cliente);

            await clienteRepository.AtualizarAsync(cliente);

            return ConverterParaResponse(cliente);
        }

        public async Task<ClienteResponse> ExcluirCliente(Guid id)
        {
            var cliente = await ObterClienteOuErro(id);

            //Pedidos, horários e lançamentos antigos apontam para o cliente: apagar quebraria o histórico
            if (await pedidoRepository.ExisteDoClienteAsync(cliente.Id)
                || await agendamentoRepository.ExisteDoClienteAsync(cliente.Id)
                || await lancamentoRepository.ExisteDoClienteAsync(cliente.Id))
            {
                throw new ConflitoException("Este cliente tem pedidos, horários ou lançamentos e não pode ser excluído.");
            }

            await clienteRepository.ExcluirAsync(cliente);

            return ConverterParaResponse(cliente);
        }

        public async Task<ClienteResponse> ObterClientePorId(Guid id)
        {
            return ConverterParaResponse(await ObterClienteOuErro(id));
        }

        public async Task<List<ClienteResponse>> ObterTodosClientes()
        {
            var clientes = await clienteRepository.ObterTodosAsync();
            return clientes.Select(ConverterParaResponse).ToList();
        }

        #region Métodos auxiliares

        //Mesma resposta para "não existe" e "é de outra empresa", para não revelar que o id existe
        private async Task<Cliente> ObterClienteOuErro(Guid id)
        {
            return await clienteRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Cliente não encontrado.");
        }

        private static void PreencherCliente(Cliente cliente, ClienteRequest request)
        {
            cliente.Nome = request.nome?.Trim() ?? string.Empty;
            cliente.Telefone = TextoOuNulo(request.telefone);
            cliente.Email = TextoOuNulo(request.email)?.ToLowerInvariant();
            cliente.Observacoes = TextoOuNulo(request.observacoes);
        }

        private static void Validar(Cliente cliente)
        {
            var result = new ClienteValidator().Validate(cliente);

            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }
        }

        private static string? TextoOuNulo(string? texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        }

        private static ClienteResponse ConverterParaResponse(Cliente cliente)
        {
            return new ClienteResponse(
                    cliente.Id,
                    cliente.Nome,
                    cliente.Telefone,
                    cliente.Email,
                    cliente.Observacoes,
                    cliente.DataCadastro
                );
        }

        #endregion
    }
}
