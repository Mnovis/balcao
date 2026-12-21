//Contas de data da agenda. A API trabalha só com instantes UTC; a tela mostra e recebe no
//horário de Brasília. Toda conversão entre os dois acontece aqui.

//ponytail: o Brasil não tem horário de verão desde 2019, então Brasília é sempre UTC-3.
//Se ele voltar, trocar este deslocamento fixo por um cálculo com Intl (timeZone "America/Sao_Paulo").
const DESLOCAMENTO_BRASILIA = "-03:00";
const HORA_MS = 60 * 60 * 1000;
const DIA_MS = 24 * HORA_MS;

//O instante "deslocado": os getUTC* dele dão o dia e a hora de Brasília
function relogioDeBrasilia(instante: Date): Date {
  return new Date(instante.getTime() - 3 * HORA_MS);
}

//Meia-noite de Brasília do dia do instante, como instante UTC
export function diaEmBrasilia(instante: string | Date): Date {
  const relogio = relogioDeBrasilia(new Date(instante));
  return new Date(Date.UTC(relogio.getUTCFullYear(), relogio.getUTCMonth(), relogio.getUTCDate()) + 3 * HORA_MS);
}

//Segunda-feira 00:00 de Brasília da semana do instante, como instante UTC
export function inicioDaSemana(instante: Date): Date {
  const dia = diaEmBrasilia(instante);
  const diasDesdeSegunda = (relogioDeBrasilia(dia).getUTCDay() + 6) % 7; //domingo é 0 no JavaScript
  return somarDias(dia, -diasDesdeSegunda);
}

//Os 7 dias da semana (meia-noite de Brasília de cada um), a partir da segunda
export function diasDaSemana(segunda: Date): Date[] {
  return Array.from({ length: 7 }, (_, i) => new Date(segunda.getTime() + i * DIA_MS));
}

export function somarDias(instante: Date, dias: number): Date {
  return new Date(instante.getTime() + dias * DIA_MS);
}

//"2026-12-22T14:00" digitado num <input type="datetime-local"> (Brasília) para o instante UTC em ISO
export function brasiliaParaUtc(dataHora: string): string {
  return new Date(`${dataHora}:00${DESLOCAMENTO_BRASILIA}`).toISOString();
}

//Caminho inverso: instante UTC para o valor de um <input type="datetime-local"> em Brasília
export function utcParaBrasilia(instante: string | Date): string {
  return relogioDeBrasilia(new Date(instante)).toISOString().slice(0, 16);
}

//Minutos desde a meia-noite de Brasília do dia, para posicionar o horário na grade
export function minutosNoDia(instante: string | Date, diaEmBrasilia: Date): number {
  return (new Date(instante).getTime() - diaEmBrasilia.getTime()) / 60000;
}

//"14:00"
export function formatarHora(instante: string | Date): string {
  return utcParaBrasilia(instante).slice(11, 16);
}

//"seg 22/12"
export function formatarDiaCurto(diaEmBrasilia: Date): string {
  const relogio = relogioDeBrasilia(diaEmBrasilia);
  const semana = ["dom", "seg", "ter", "qua", "qui", "sex", "sáb"][relogio.getUTCDay()];
  const dia = String(relogio.getUTCDate()).padStart(2, "0");
  const mes = String(relogio.getUTCMonth() + 1).padStart(2, "0");
  return `${semana} ${dia}/${mes}`;
}

//Horários que se sobrepõem no mesmo dia (de recursos diferentes) ficam lado a lado.
//Cada um recebe a coluna onde cabe e quantas colunas o grupo dele usa.
export function distribuirEmColunas<T extends { inicio: string; fim: string }>(
  itens: T[],
): { item: T; coluna: number; colunas: number }[] {
  const ordenados = [...itens].sort((a, b) => a.inicio.localeCompare(b.inicio) || a.fim.localeCompare(b.fim));
  const resultado: { item: T; coluna: number; colunas: number }[] = [];
  let grupo: { item: T; coluna: number; colunas: number }[] = [];
  let fimDoGrupo = "";
  let fimDasColunas: string[] = [];

  for (const item of ordenados) {
    //Começa depois que todo o grupo terminou: fecha o grupo e abre outro
    if (grupo.length > 0 && item.inicio >= fimDoGrupo) {
      grupo.forEach((g) => (g.colunas = fimDasColunas.length));
      grupo = [];
      fimDasColunas = [];
    }

    let coluna = fimDasColunas.findIndex((fim) => fim <= item.inicio);
    if (coluna === -1) coluna = fimDasColunas.length;
    fimDasColunas[coluna] = item.fim;

    const posicao = { item, coluna, colunas: 1 };
    grupo.push(posicao);
    resultado.push(posicao);
    fimDoGrupo = grupo.length === 1 || item.fim > fimDoGrupo ? item.fim : fimDoGrupo;
  }

  grupo.forEach((g) => (g.colunas = fimDasColunas.length));
  return resultado;
}

//Meses do financeiro. O vencimento é um dia do calendário ("2026-12-10"), sem hora e sem fuso:
//não passa por conversão nenhuma, só muda de formato.

//"2026-12-21": o dia de hoje no calendário de Brasília
export function hojeEmBrasilia(agora: Date): string {
  return relogioDeBrasilia(agora).toISOString().slice(0, 10);
}

//"2026-12" mais 1 mês dá "2027-01"
export function somarMeses(mes: string, meses: number): string {
  const [ano, numero] = mes.split("-").map(Number);
  return new Date(Date.UTC(ano, numero - 1 + meses, 1)).toISOString().slice(0, 7);
}

//"2026-12" vira "dezembro de 2026"
export function nomeDoMes(mes: string): string {
  const [ano, numero] = mes.split("-").map(Number);
  return new Date(Date.UTC(ano, numero - 1, 1)).toLocaleDateString("pt-BR", { month: "long", year: "numeric", timeZone: "UTC" });
}

//"2026-12-10" vira "10/12/2026"
export function formatarDiaDoCalendario(dia: string): string {
  const [ano, mes, numero] = dia.split("-");
  return `${numero}/${mes}/${ano}`;
}
