using Api.Balcao.Domain.Entities;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class ConviteValidator : AbstractValidator<Convite>
    {
        public ConviteValidator()
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(c => c.Email)
                .NotEmpty().WithMessage("Informe o email de quem vai ser convidado.")
                .MaximumLength(150).WithMessage("O email deve ter no máximo 150 caracteres.")
                .EmailAddress().WithMessage("Informe um endereço de email válido.");
        }
    }
}
