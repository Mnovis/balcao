using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Validators;
using FluentValidation;

namespace Api.Balcao.Application.Services
{
    //Nenhum método aqui trata de empresa: o filtro global e o SaveChanges do DataContext cuidam disso
    public class RecursoService(IRecursoRepository recursoRepository) : IRecursoService
    {
        public async Task<RecursoResponse> CriarRecurso(RecursoRequest request)
        {
            var recurso = new Recurso();
            Preencher(recurso, request);
            await Validar(recurso);

            await recursoRepository.InserirAsync(recurso);

            return ConverterParaResponse(recurso);
        }

        public async Task<RecursoResponse> AtualizarRecurso(Guid id, RecursoRequest request)
        {
            var recurso = await ObterRecursoOuErro(id);
            Preencher(recurso, request);
            await Validar(recurso);

            await recursoRepository.AtualizarAsync(recurso);

            return ConverterParaResponse(recurso);
        }

        //Desativar tira o recurso das marcações novas sem apagar os horários antigos
        public async Task<RecursoResponse> AlterarSituacaoRecurso(Guid id, bool ativo)
        {
            var recurso = await ObterRecursoOuErro(id);
            recurso.Ativo = ativo;

            await recursoRepository.AtualizarAsync(recurso);

            return ConverterParaResponse(recurso);
        }

        public async Task<RecursoResponse> ObterRecursoPorId(Guid id)
        {
            return ConverterParaResponse(await ObterRecursoOuErro(id));
        }

        public async Task<List<RecursoResponse>> ObterTodosRecursos()
        {
            return (await recursoRepository.ObterTodosAsync()).Select(ConverterParaResponse).ToList();
        }

        #region Métodos auxiliares

        //Mesma resposta para "não existe" e "é de outra empresa", para não revelar que o id existe
        private async Task<Recurso> ObterRecursoOuErro(Guid id)
        {
            return await recursoRepository.ObterPorIdAsync(id)
                ?? throw new ApplicationException("Recurso não encontrado.");
        }

        private static void Preencher(Recurso recurso, RecursoRequest request)
        {
            recurso.Nome = request.nome?.Trim() ?? string.Empty;
            //Tipo desconhecido vira 0, e o validator responde com a lista de tipos aceitos
            recurso.Tipo = Enum.TryParse<TipoRecurso>(request.tipo, ignoreCase: true, out var tipo) && Enum.IsDefined(tipo)
                ? tipo
                : 0;
        }

        private async Task Validar(Recurso recurso)
        {
            var result = new RecursoValidator().Validate(recurso);

            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }

            //ponytail: dois cadastros com o mesmo nome no mesmo instante passam por aqui
            //e o segundo cai no índice único (erro 500). Tratar como 409 se isso aparecer na prática.
            if (await recursoRepository.ExisteNomeAsync(recurso.Nome, recurso.Id))
            {
                throw new ConflitoException($"Já existe um recurso chamado {recurso.Nome}.");
            }
        }

        private static RecursoResponse ConverterParaResponse(Recurso recurso) =>
            new(recurso.Id, recurso.Nome, recurso.Tipo.ToString(), recurso.Ativo, recurso.DataCadastro);

        #endregion
    }
}
