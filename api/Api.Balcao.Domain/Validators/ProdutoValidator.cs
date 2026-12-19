using Api.Balcao.Domain.Entities;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class ProdutoValidator : AbstractValidator<Produto>
    {
        public ProdutoValidator()
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(p => p.Nome)
                .NotEmpty().WithMessage("Informe o nome do produto.")
                .MaximumLength(150).WithMessage("O nome do produto deve ter no máximo 150 caracteres.");

            RuleFor(p => p.Sku)
                .MaximumLength(40).WithMessage("O SKU deve ter no máximo 40 caracteres.");

            //Mesma precisão do banco (numeric(12,2)): nada é arredondado escondido
            RuleFor(p => p.Preco)
                .GreaterThanOrEqualTo(0).WithMessage("O preço não pode ser negativo.")
                .PrecisionScale(12, 2, true).WithMessage("O preço deve ter no máximo 2 casas decimais e 10 dígitos antes da vírgula.");

            RuleFor(p => p.Custo)
                .GreaterThanOrEqualTo(0).WithMessage("O custo não pode ser negativo.")
                .PrecisionScale(12, 2, true).WithMessage("O custo deve ter no máximo 2 casas decimais e 10 dígitos antes da vírgula.");

            RuleFor(p => p.Unidade)
                .NotEmpty().WithMessage("Informe a unidade do produto (un, kg, saco...).")
                .MaximumLength(10).WithMessage("A unidade deve ter no máximo 10 caracteres.");

            //Quantidade aceita 3 casas, para vender 1,5 kg de carne
            RuleFor(p => p.EstoqueMinimo)
                .GreaterThanOrEqualTo(0).WithMessage("O estoque mínimo não pode ser negativo.")
                .PrecisionScale(12, 3, true).WithMessage("O estoque mínimo deve ter no máximo 3 casas decimais.");
        }
    }
}
