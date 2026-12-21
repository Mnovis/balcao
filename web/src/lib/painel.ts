//Contas do filtro de período do painel. Os dias são do calendário de Brasília ("2026-12-21"),
//e a API recebe exatamente esses dias, com os dois inclusos.

export type Atalho = "7dias" | "30dias" | "esteMes" | "mesPassado";

export type Periodo = { de: string; ate: string };

const DIA_MS = 24 * 60 * 60 * 1000;

function dia(data: Date): string {
  return data.toISOString().slice(0, 10);
}

//hoje: "2026-12-21", o dia de hoje em Brasília (hojeEmBrasilia, de lib/datas)
export function periodoDoAtalho(atalho: Atalho, hoje: string): Periodo {
  const [ano, mes] = hoje.split("-").map(Number);
  const hojeUtc = Date.parse(hoje);

  switch (atalho) {
    case "7dias":
      return { de: dia(new Date(hojeUtc - 6 * DIA_MS)), ate: hoje };
    case "30dias":
      return { de: dia(new Date(hojeUtc - 29 * DIA_MS)), ate: hoje };
    case "esteMes":
      return { de: dia(new Date(Date.UTC(ano, mes - 1, 1))), ate: hoje };
    case "mesPassado":
      //Dia 0 do mês atual é o último dia do mês anterior
      return { de: dia(new Date(Date.UTC(ano, mes - 2, 1))), ate: dia(new Date(Date.UTC(ano, mes - 1, 0))) };
  }
}

//"+12%" ou "−5%" em relação ao período anterior. Sem nada antes, não há porcentagem que faça sentido.
export function variacao(atual: number, anterior: number): string | null {
  if (anterior === 0) return null;
  const porcento = Math.round(((atual - anterior) / anterior) * 100);
  if (porcento === 0) return "igual";
  return porcento > 0 ? `+${porcento}%` : `−${Math.abs(porcento)}%`;
}

//"2026-12-21" vira "21/12"
export function diaCurto(dia: string): string {
  return `${dia.slice(8, 10)}/${dia.slice(5, 7)}`;
}
