//O banco guarda as datas em UTC; aqui elas viram o horário de Brasília, só na tela
export function formatarData(dataUtc: string): string {
  return new Date(dataUtc).toLocaleDateString("pt-BR", { timeZone: "America/Sao_Paulo" });
}

export function formatarDataHora(dataUtc: string): string {
  return new Date(dataUtc).toLocaleString("pt-BR", {
    timeZone: "America/Sao_Paulo",
    dateStyle: "short",
    timeStyle: "short",
  });
}

//R$ 1.234,50
export function formatarMoeda(valor: number): string {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

//1,5 · 10 · 0,125 (até 3 casas, sem zeros sobrando)
export function formatarQuantidade(valor: number): string {
  return valor.toLocaleString("pt-BR", { maximumFractionDigits: 3 });
}
