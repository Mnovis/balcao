namespace Api.Balcao.Domain.Exceptions
{
    /// <summary>
    /// O pedido é válido, mas bate de frente com algo que já existe (ex.: SKU repetido).
    /// O controller devolve 409 (Conflict).
    /// </summary>
    public class ConflitoException(string message) : ApplicationException(message);
}
