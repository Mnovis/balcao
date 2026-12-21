namespace Api.Balcao.Application.DTOs
{
    public record ModuloResponse(
            string modulo,
            bool ativo, //vale de verdade: o menu e as telas usam este
            bool bloqueadoPeloPlano //o Dono ligou, mas passa do limite do plano Grátis
        );
}
