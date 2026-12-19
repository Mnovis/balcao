namespace Api.Balcao.Domain.Enums
{
    public enum TipoMovimento
    {
        Entrada = 1, //compra, reposição: soma
        Saida = 2, //venda, uso, perda: subtrai
        Ajuste = 3 //correção depois de contar: soma ou subtrai
    }
}
