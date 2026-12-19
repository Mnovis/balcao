//O banco guarda as datas em UTC; aqui elas viram o horário de Brasília, só na tela
export function formatarData(dataUtc: string): string {
  return new Date(dataUtc).toLocaleDateString("pt-BR", { timeZone: "America/Sao_Paulo" });
}
