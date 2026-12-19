using Api.Balcao.Domain.Entities;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class EmpresaValidator : AbstractValidator<Empresa>
    {
        public EmpresaValidator()
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(e => e.Nome)
                .NotEmpty().WithMessage("Informe o nome da empresa.")
                .MinimumLength(2).WithMessage("O nome da empresa deve ter no mínimo 2 caracteres.")
                .MaximumLength(150).WithMessage("O nome da empresa deve ter no máximo 150 caracteres.");

            //Slug: nome curto usado na URL, como "tijolo" ou "loja-do-ze"
            RuleFor(e => e.Slug)
                .NotEmpty().WithMessage("Informe o slug da empresa.")
                .MaximumLength(60).WithMessage("O slug deve ter no máximo 60 caracteres.")
                .Matches(@"^[a-z0-9]+(-[a-z0-9]+)*$")
                .WithMessage("O slug deve ter só letras minúsculas sem acento, números e hífens.");

            RuleFor(e => e.Segmento)
                .NotEmpty().WithMessage("Informe o segmento da empresa.")
                .MaximumLength(50).WithMessage("O segmento deve ter no máximo 50 caracteres.");
        }
    }
}
