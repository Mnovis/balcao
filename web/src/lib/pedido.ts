//Regras do pedido que a tela precisa saber antes de chamar a API.
//Espelham a entidade Pedido do back: a API continua sendo quem decide.

export type TipoPedido = "Pedido" | "Orcamento";
export type StatusPedido = "Aberto" | "Recebido" | "EmPreparo" | "Pronto" | "Entregue" | "Cancelado";

export const NOMES_STATUS: Record<StatusPedido, string> = {
  Aberto: "Aberto",
  Recebido: "Recebido",
  EmPreparo: "Em preparo",
  Pronto: "Pronto",
  Entregue: "Entregue",
  Cancelado: "Cancelado",
};

const PROXIMO: Partial<Record<StatusPedido, StatusPedido>> = {
  Recebido: "EmPreparo",
  EmPreparo: "Pronto",
  Pronto: "Entregue",
};

//Quantidade x preço arredondado em centavos, igual à API (1,5 kg x R$ 39,90 = R$ 59,85).
//A conta é feita em números inteiros: com decimais, o JavaScript erra (0,1 + 0,2 = 0,30000000000000004).
export function totalDoItem(quantidade: number, precoUnitario: number): number {
  return centavosDoItem(quantidade, precoUnitario) / 100;
}

export function totalDoPedido(itens: { quantidade: number; precoUnitario: number }[]): number {
  return itens.reduce((soma, item) => soma + centavosDoItem(item.quantidade, item.precoUnitario), 0) / 100;
}

//Quantidade em milésimos x preço em centavos = valor em centésimos de milésimo; volta para centavos arredondando
function centavosDoItem(quantidade: number, precoUnitario: number): number {
  const milesimos = Math.round(quantidade * 1000);
  const centavos = Math.round(precoUnitario * 100);
  return Math.round((milesimos * centavos) / 1000);
}

//Próximo status do botão "avançar", ou null quando não há próximo passo
export function proximoStatus(status: StatusPedido): StatusPedido | null {
  return PROXIMO[status] ?? null;
}

export function podeCancelar(status: StatusPedido): boolean {
  return status !== "Entregue" && status !== "Cancelado";
}

export function podeConverter(tipo: TipoPedido, status: StatusPedido): boolean {
  return tipo === "Orcamento" && status === "Aberto";
}
