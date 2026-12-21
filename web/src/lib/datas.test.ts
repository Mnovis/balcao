import { describe, expect, it } from "vitest";
import {
  brasiliaParaUtc,
  diaEmBrasilia,
  diasDaSemana,
  distribuirEmColunas,
  formatarDiaCurto,
  formatarDiaDoCalendario,
  formatarHora,
  hojeEmBrasilia,
  inicioDaSemana,
  minutosNoDia,
  nomeDoMes,
  somarMeses,
  utcParaBrasilia,
} from "./datas";

describe("datas da agenda (Brasília = UTC-3)", () => {
  it("converte o horário digitado em Brasília para UTC e volta", () => {
    expect(brasiliaParaUtc("2026-12-22T14:00")).toBe("2026-12-22T17:00:00.000Z");
    expect(brasiliaParaUtc("2026-12-22T22:30")).toBe("2026-12-23T01:30:00.000Z"); //vira o dia em UTC
    expect(utcParaBrasilia("2026-12-23T01:30:00Z")).toBe("2026-12-22T22:30");
    expect(formatarHora("2026-12-22T17:00:00Z")).toBe("14:00");
  });

  it("a semana começa na segunda 00:00 de Brasília", () => {
    //Terça 22/12 às 14h de Brasília
    expect(inicioDaSemana(new Date("2026-12-22T17:00:00Z")).toISOString()).toBe("2026-12-21T03:00:00.000Z");
    //Domingo 27/12 às 23h de Brasília (segunda 02h em UTC): ainda é a semana do dia 21
    expect(inicioDaSemana(new Date("2026-12-28T02:00:00Z")).toISOString()).toBe("2026-12-21T03:00:00.000Z");
    //Segunda 21/12 à meia-noite em ponto
    expect(inicioDaSemana(new Date("2026-12-21T03:00:00Z")).toISOString()).toBe("2026-12-21T03:00:00.000Z");
  });

  it("acha a meia-noite de Brasília do dia, mesmo quando em UTC já é outro dia", () => {
    expect(diaEmBrasilia("2026-12-23T01:30:00Z").toISOString()).toBe("2026-12-22T03:00:00.000Z");
    expect(diaEmBrasilia("2026-12-22T03:00:00Z").toISOString()).toBe("2026-12-22T03:00:00.000Z");
  });

  it("lista os 7 dias e escreve cada um como na tela", () => {
    const dias = diasDaSemana(new Date("2026-12-21T03:00:00Z")).map(formatarDiaCurto);
    expect(dias).toEqual(["seg 21/12", "ter 22/12", "qua 23/12", "qui 24/12", "sex 25/12", "sáb 26/12", "dom 27/12"]);
  });

  it("posiciona o horário pelos minutos desde a meia-noite de Brasília", () => {
    const terca = new Date("2026-12-22T03:00:00Z");
    expect(minutosNoDia("2026-12-22T17:00:00Z", terca)).toBe(14 * 60);
    expect(minutosNoDia("2026-12-22T17:30:00Z", terca)).toBe(14 * 60 + 30);
  });
});

describe("distribuirEmColunas", () => {
  const h = (inicio: string, fim: string) => ({ inicio: `2026-12-22T${inicio}:00Z`, fim: `2026-12-22T${fim}:00Z` });

  it("horários sem sobreposição ocupam a largura toda", () => {
    const r = distribuirEmColunas([h("10:00", "11:00"), h("11:00", "12:00")]);
    expect(r.map((p) => [p.coluna, p.colunas])).toEqual([
      [0, 1],
      [0, 1],
    ]);
  });

  it("horários que se sobrepõem ficam lado a lado, e a coluna livre é reaproveitada", () => {
    const r = distribuirEmColunas([h("10:00", "12:00"), h("10:30", "11:00"), h("11:00", "11:30")]);
    expect(r.map((p) => [p.coluna, p.colunas])).toEqual([
      [0, 2],
      [1, 2],
      [1, 2],
    ]);
  });
});

describe("meses do financeiro", () => {
  it("hoje em Brasília vira o dia anterior antes das 3h UTC", () => {
    expect(hojeEmBrasilia(new Date("2027-01-01T02:59:00Z"))).toBe("2026-12-31");
    expect(hojeEmBrasilia(new Date("2027-01-01T03:00:00Z"))).toBe("2027-01-01");
  });

  it("soma meses virando o ano para frente e para trás", () => {
    expect(somarMeses("2026-12", 1)).toBe("2027-01");
    expect(somarMeses("2027-01", -1)).toBe("2026-12");
    expect(somarMeses("2026-03", 12)).toBe("2027-03");
  });

  it("escreve o mês e o vencimento sem mudar o dia", () => {
    expect(nomeDoMes("2026-12")).toBe("dezembro de 2026");
    expect(formatarDiaDoCalendario("2026-12-01")).toBe("01/12/2026");
  });
});
