using Api.Balcao.Domain.Entities;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class ClienteValidator : AbstractValidator<Cliente>
    {
        public ClienteValidator()
        {
            RuleFor(c => c.Nome)
                .NotEmpty().WithMessage("Informe o nome do cliente.")
                .MaximumLength(150).WithMessage("Informe no máximo 150 caracteres.");

            //Telefone e email são opcionais, mas se vierem precisam ser válidos
            RuleFor(c => c.Telefone)
                .MaximumLength(20).WithMessage("Informe no máximo 20 caracteres.")
                .Matches(@"^[0-9()+\-\s]{8,20}$").WithMessage("Informe um telefone válido, como (21) 99999-9999.")
                .When(c => !string.IsNullOrWhiteSpace(c.Telefone));

            RuleFor(c => c.Email)
                .MaximumLength(150).WithMessage("Informe no máximo 150 caracteres.")
                .EmailAddress().WithMessage("Informe um endereço de email válido.")
                .When(c => !string.IsNullOrWhiteSpace(c.Email));

            RuleFor(c => c.Observacoes)
                .MaximumLength(1000).WithMessage("Informe no máximo 1000 caracteres.");
        }
    }
}
