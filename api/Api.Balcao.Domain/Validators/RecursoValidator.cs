using Api.Balcao.Domain.Entities;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class RecursoValidator : AbstractValidator<Recurso>
    {
        public RecursoValidator()
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(r => r.Nome)
                .NotEmpty().WithMessage("Informe o nome do recurso.")
                .MaximumLength(100).WithMessage("O nome do recurso deve ter no máximo 100 caracteres.");

            RuleFor(r => r.Tipo)
                .IsInEnum().WithMessage("Informe o tipo do recurso: Profissional, Sala ou Imovel.");
        }
    }
}
