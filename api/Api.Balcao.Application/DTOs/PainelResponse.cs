namespace Api.Balcao.Application.DTOs
{
    //Cada bloco é nulo quando o módulo dele está desligado (sem Agenda, sem ocupação)
    public record PainelResponse(
            DateOnly de,
            DateOnly ate,
            DateOnly anteriorDe, //o período anterior, do mesmo tamanho, para a comparação
            DateOnly anteriorAte,
            DateTime calculadoEm,
            FaturamentoDoPainel? faturamento,
            PedidosDoPainel? pedidos,
            AgendaDoPainel? agenda,
            ClientesDoPainel clientes
        );

    public record FaturamentoDoPainel(decimal total, decimal totalAnterior, List<ValorDoDia> porDia);

    public record ValorDoDia(DateOnly dia, decimal valor);

    public record PedidosDoPainel(int entregues, int entreguesAnterior, List<StatusDoPainel> porStatus, List<ProdutoDoPainel> maisVendidos);

    public record StatusDoPainel(string status, int quantidade);

    public record ProdutoDoPainel(string nome, decimal quantidade, decimal valor);

    //Ocupação de 0 a 1 (0,25 = 25% das horas abertas)
    public record AgendaDoPainel(double horasMarcadas, double horasAbertas, double ocupacao, double ocupacaoAnterior, List<RecursoDoPainel> porRecurso);

    public record RecursoDoPainel(string nome, double horasMarcadas, double ocupacao);

    public record ClientesDoPainel(int novos, int novosAnterior, List<QuantidadeDoDia> porDia);

    //Arquivo pronto para download: o nome vai no cabeçalho Content-Disposition
    public record ArquivoCsv(string nome, byte[] conteudo);

    public record QuantidadeDoDia(DateOnly dia, int quantidade);
}
