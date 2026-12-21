using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Entities
{
    public class AgendamentoTests
    {
        private static readonly DateTime Agora = new(2026, 12, 21, 15, 0, 0, DateTimeKind.Utc);

        private static Agendamento Horario(DateTime inicio) =>
            new() { ClienteId = Guid.NewGuid(), RecursoId = Guid.NewGuid(), Inicio = inicio, Fim = inicio.AddHours(1) };

        [Fact]
        public void ConcluiSoDepoisQueComeca()
        {
            var futuro = Horario(Agora.AddHours(2));
            futuro.Invoking(a => a.Concluir(Agora)).Should().Throw<ConflitoException>().WithMessage("*já começou*");

            var comecou = Horario(Agora.AddMinutes(-10));
            comecou.Concluir(Agora);
            comecou.Status.Should().Be(StatusAgendamento.Concluido);
        }

        [Fact]
        public void ConcluidoECanceladoSaoFinais()
        {
            var cancelado = Horario(Agora.AddHours(2));
            cancelado.Cancelar();

            cancelado.Invoking(a => a.Cancelar()).Should().Throw<ConflitoException>().WithMessage("Não é possível cancelar um horário cancelado.");
            cancelado.Invoking(a => a.Remarcar(a.ClienteId, a.RecursoId, Agora.AddHours(5), Agora.AddHours(6), null))
                .Should().Throw<ConflitoException>();

            var concluido = Horario(Agora.AddHours(-2));
            concluido.Concluir(Agora);
            concluido.Invoking(a => a.Cancelar()).Should().Throw<ConflitoException>().WithMessage("Não é possível cancelar um horário concluído.");
        }

        [Fact]
        public void RemarcarTrocaHorarioERecurso()
        {
            var horario = Horario(Agora.AddHours(2));
            var outroRecurso = Guid.NewGuid();

            horario.Remarcar(horario.ClienteId, outroRecurso, Agora.AddDays(1), Agora.AddDays(1).AddMinutes(30), "Trazer toalha");

            horario.RecursoId.Should().Be(outroRecurso);
            horario.Inicio.Should().Be(Agora.AddDays(1));
            horario.Observacoes.Should().Be("Trazer toalha");
            horario.Status.Should().Be(StatusAgendamento.Marcado);
        }
    }
}
