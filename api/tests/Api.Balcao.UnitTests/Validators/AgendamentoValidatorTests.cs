using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Validators;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Validators
{
    public class AgendamentoValidatorTests
    {
        private static readonly DateTime Agora = new(2026, 12, 21, 15, 0, 0, DateTimeKind.Utc);

        private static List<string> Erros(DateTime inicio, DateTime fim) =>
            new AgendamentoValidator(Agora)
                .Validate(new Agendamento { ClienteId = Guid.NewGuid(), RecursoId = Guid.NewGuid(), Inicio = inicio, Fim = fim })
                .Errors.Select(e => e.ErrorMessage).ToList();

        [Fact]
        public void HorarioValidoPassa() =>
            Erros(Agora.AddHours(1), Agora.AddHours(2)).Should().BeEmpty();

        [Fact]
        public void HorarioQueJaPassouEFimAntesDoInicioSaoRecusados()
        {
            Erros(Agora.AddMinutes(-1), Agora.AddHours(1)).Should().Contain("Não é possível marcar um horário que já passou.");
            Erros(Agora.AddHours(2), Agora.AddHours(2)).Should().Contain("O fim precisa ser depois do início.");
            Erros(Agora.AddHours(2), Agora.AddHours(1)).Should().Contain("O fim precisa ser depois do início.");
        }

        [Fact]
        public void DuracaoDeNoMaximoDozeHoras()
        {
            Erros(Agora.AddHours(1), Agora.AddHours(13)).Should().BeEmpty();
            Erros(Agora.AddHours(1), Agora.AddHours(13).AddMinutes(1)).Should().Contain("Um horário pode durar no máximo 12 horas.");
        }
    }
}
