using Api.Balcao.Domain.Entities;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class MensalidadeValidator : AbstractValidator<Mensalidade>
    {
        public MensalidadeValidator()
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(m => m.ClienteId)
                .NotEmpty().WithMessage("Informe o cliente da mensalidade.");

            RuleFor(m => m.Descricao)
                .NotEmpty().WithMessage("Informe a descrição (ex.: Plano mensal).")
                .MaximumLength(100).WithMessage("A descrição deve ter no máximo 100 caracteres.");

            RuleFor(m => m.Valor)
                .GreaterThan(0).WithMessage("O valor precisa ser maior que zero.")
                .PrecisionScale(12, 2, true).WithMessage("O valor deve ter no máximo 2 casas decimais e 10 dígitos antes da vírgula.");

            RuleFor(m => m.DiaVencimento)
                .InclusiveBetween(1, 28).WithMessage("O dia do vencimento deve ser de 1 a 28, para existir em todo mês.");
        }
    }
}
