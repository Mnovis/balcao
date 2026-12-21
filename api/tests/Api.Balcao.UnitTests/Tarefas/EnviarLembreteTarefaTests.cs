using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Tarefas
{
    public class EnviarLembreteTarefaTests
    {
        [Fact]
        public void EmailMostraOHorarioDeBrasiliaEProtegeOsNomes()
        {
            //17:00 UTC = 14:00 em Brasília (UTC-3)
            var agendamento = new Agendamento
            {
                Inicio = new DateTime(2026, 12, 22, 17, 0, 0, DateTimeKind.Utc),
                Fim = new DateTime(2026, 12, 22, 18, 30, 0, DateTimeKind.Utc),
                Cliente = new Cliente { Nome = "Ana <b>" },
                Recurso = new Recurso { Nome = "Casa 3 quartos, Recreio" }
            };

            var (assunto, html, texto) = EnviarLembreteTarefa.MontarEmail("Chave Certa Imóveis", agendamento);

            assunto.Should().Be("Lembrete: seu horário na Chave Certa Imóveis em 22/12 às 14:00");
            texto.Should().Contain("Casa 3 quartos, Recreio, 22/12 (terça-feira), das 14:00 às 15:30.");
            html.Should().Contain("Ana &lt;b&gt;").And.NotContain("Ana <b>");
        }
    }
}
