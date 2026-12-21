using Api.Balcao.Domain.Entities;
using FluentValidation;

namespace Api.Balcao.Domain.Validators
{
    /// <summary>
    /// Recebe o "agora" de fora, para o teste conseguir fixar o relógio.
    /// </summary>
    public class AgendamentoValidator : AbstractValidator<Agendamento>
    {
        public const int DuracaoMaximaEmHoras = 12;

        public AgendamentoValidator(DateTime agora)
        {
            //Para no primeiro erro de cada campo: uma mensagem por campo
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(a => a.ClienteId)
                .NotEmpty().WithMessage("Informe o cliente.");

            RuleFor(a => a.RecursoId)
                .NotEmpty().WithMessage("Informe o recurso.");

            RuleFor(a => a.Inicio)
                .GreaterThan(agora).WithMessage("Não é possível marcar um horário que já passou.");

            RuleFor(a => a.Fim)
                .GreaterThan(a => a.Inicio).WithMessage("O fim precisa ser depois do início.")
                .Must((a, fim) => fim - a.Inicio <= TimeSpan.FromHours(DuracaoMaximaEmHoras))
                    .WithMessage($"Um horário pode durar no máximo {DuracaoMaximaEmHoras} horas.");

            RuleFor(a => a.Observacoes)
                .MaximumLength(500).WithMessage("As observações devem ter no máximo 500 caracteres.");
        }
    }
}
