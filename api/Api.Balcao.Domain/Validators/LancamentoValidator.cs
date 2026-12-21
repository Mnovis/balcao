using Api.Balcao.Domain.Entities;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class LancamentoValidator : AbstractValidator<Lancamento>
    {
        public LancamentoValidator()
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(l => l.Tipo)
                .IsInEnum().WithMessage("Informe o tipo: Receita ou Despesa.");

            RuleFor(l => l.Descricao)
                .NotEmpty().WithMessage("Informe a descrição do lançamento.")
                .MaximumLength(150).WithMessage("A descrição deve ter no máximo 150 caracteres.");

            RuleFor(l => l.Categoria)
                .NotEmpty().WithMessage("Informe a categoria (Venda, Aluguel, Fornecedor...).")
                .MaximumLength(50).WithMessage("A categoria deve ter no máximo 50 caracteres.");

            //Mesma precisão do banco (numeric(12,2)): nada é arredondado escondido
            RuleFor(l => l.Valor)
                .GreaterThan(0).WithMessage("O valor precisa ser maior que zero.")
                .PrecisionScale(12, 2, true).WithMessage("O valor deve ter no máximo 2 casas decimais e 10 dígitos antes da vírgula.");

            RuleFor(l => l.Vencimento)
                .InclusiveBetween(new DateOnly(2000, 1, 1), new DateOnly(2100, 12, 31)).WithMessage("Informe um vencimento válido.");
        }
    }
}
