using Api.Balcao.Application.Helpers;
using FluentAssertions;
using System.Text;

namespace Api.Balcao.UnitTests.Helpers
{
    public class CsvTests
    {
        [Fact]
        public void TextoComPontoEVirgulaOuAspasNaoQuebraAColuna()
        {
            var bytes = Csv.Montar([["Nome", "Obs"], ["Ana; Maria", "disse \"oi\""], ["Beto", null]]);

            bytes.Take(3).Should().Equal(Encoding.UTF8.GetPreamble()); //BOM para o Excel ler os acentos
            Encoding.UTF8.GetString(bytes[3..]).Should().Be("Nome;Obs\r\n\"Ana; Maria\";\"disse \"\"oi\"\"\"\r\nBeto;\r\n");
        }

        [Fact]
        public void TextoQueComecaComoFormulaNaoViraFormulaNoExcel()
        {
            var texto = Encoding.UTF8.GetString(Csv.Montar([["=1+1", "@soma", "-12,50"]])[3..]);

            texto.Should().Be("'=1+1;'@soma;-12,50\r\n"); //número negativo continua número
        }

        [Fact]
        public void DinheiroComVirgulaNosCentavosESemSeparadorDeMilhar()
        {
            Csv.Dinheiro(1234.5m).Should().Be("1234,50");
            Csv.Quantidade(2.5m).Should().Be("2,5");
        }
    }
}
