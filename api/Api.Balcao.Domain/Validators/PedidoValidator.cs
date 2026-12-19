using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    public class PedidoValidator : AbstractValidator<Pedido>
    {
        public PedidoValidator()
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(p => p.Itens)
                .NotEmpty().WithMessage("Adicione pelo menos um item.");

            RuleFor(p => p.ClienteId)
                .NotEmpty().WithMessage("Informe o cliente do orçamento.")
                .When(p => p.Tipo == TipoPedido.Orcamento);

            RuleFor(p => p.Observacoes)
                .MaximumLength(500).WithMessage("As observações devem ter no máximo 500 caracteres.");

            RuleForEach(p => p.Itens).ChildRules(item =>
            {
                item.RuleFor(i => i.Quantidade)
                    .GreaterThan(0).WithMessage("A quantidade de cada item deve ser maior que zero.")
                    .PrecisionScale(12, 3, true).WithMessage("A quantidade de cada item deve ter no máximo 3 casas decimais.");

                item.RuleFor(i => i.PrecoUnitario)
                    .GreaterThanOrEqualTo(0).WithMessage("O preço de um item não pode ser negativo.");
            });
        }
    }
}
