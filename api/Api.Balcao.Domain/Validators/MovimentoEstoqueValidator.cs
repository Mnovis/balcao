using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class MovimentoEstoqueValidator : AbstractValidator<MovimentoEstoque>
    {
        public MovimentoEstoqueValidator()
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(m => m.Tipo)
                .IsInEnum().WithMessage("Informe o tipo do movimento: Entrada, Saida ou Ajuste.");

            //Uma regra por tipo: num encadeamento, o When vale para todos os validadores anteriores
            RuleFor(m => m.Quantidade)
                .GreaterThan(0).WithMessage("A quantidade deve ser maior que zero.")
                .When(m => m.Tipo == TipoMovimento.Entrada);

            //Na saída a quantidade é gravada negativa: menor que zero aqui quer dizer "informada maior que zero"
            RuleFor(m => m.Quantidade)
                .LessThan(0).WithMessage("A quantidade deve ser maior que zero.")
                .When(m => m.Tipo == TipoMovimento.Saida);

            RuleFor(m => m.Quantidade)
                .NotEqual(0).WithMessage("A quantidade do ajuste não pode ser zero.")
                .When(m => m.Tipo == TipoMovimento.Ajuste);

            RuleFor(m => m.Quantidade)
                .PrecisionScale(12, 3, true).WithMessage("A quantidade deve ter no máximo 3 casas decimais.");

            RuleFor(m => m.Motivo)
                .MaximumLength(200).WithMessage("O motivo deve ter no máximo 200 caracteres.");
        }
    }
}
