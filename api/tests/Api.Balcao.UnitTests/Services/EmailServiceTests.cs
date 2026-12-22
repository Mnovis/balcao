using Api.Balcao.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Balcao.UnitTests.Services
{
    /// <summary>
    /// Quando o e-mail sai e quando fica só no log. O servidor SMTP aponta para uma porta fechada:
    /// se o serviço tentar enviar, a conexão falha e o teste percebe.
    /// </summary>
    public class EmailServiceTests
    {
        private static EmailService Servico(Dictionary<string, string?> configuracao) =>
            new(new ConfigurationBuilder().AddInMemoryCollection(configuracao).Build(), NullLogger<EmailService>.Instance);

        private static readonly Dictionary<string, string?> PortaFechada = new() { ["SMTP:Host"] = "127.0.0.1", ["SMTP:Port"] = "9" };

        [Fact]
        public async Task SemSmtpConfiguradoOEmailFicaSoNoLog()
        {
            var enviar = () => Servico([]).EnviarAsync("cliente@empresa.com.br", "Assunto", "<p>Oi</p>", "Oi");

            await enviar.Should().NotThrowAsync();
        }

        [Theory]
        [InlineData("dono@tijolo.test")]
        [InlineData("alguem@empresa.example")]
        [InlineData("ninguem@lugar.INVALID")]
        public async Task NoArEnderecoDeTesteNaoTentaEnviar(string para)
        {
            var configuracao = new Dictionary<string, string?>(PortaFechada) { ["SMTP:IgnorarEnderecosDeTeste"] = "true" };

            var enviar = () => Servico(configuracao).EnviarAsync(para, "Assunto", "<p>Oi</p>", "Oi");

            await enviar.Should().NotThrowAsync();
        }

        [Fact]
        public async Task NoComputadorEnderecoDeTesteVaiParaOSmtp()
        {
            //Sem a opção, o .test segue para o servidor (no Docker, o Mailpit): aqui a porta fechada recusa
            var enviar = () => Servico(PortaFechada).EnviarAsync("dono@tijolo.test", "Assunto", "<p>Oi</p>", "Oi");

            await enviar.Should().ThrowAsync<Exception>();
        }
    }
}
