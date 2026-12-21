import { describe, expect, it } from "vitest";
import { diaCurto, periodoDoAtalho, variacao } from "./painel";

describe("atalhos de período", () => {
  it("7 e 30 dias terminam hoje e contam hoje", () => {
    expect(periodoDoAtalho("7dias", "2026-12-21")).toEqual({ de: "2026-12-15", ate: "2026-12-21" });
    expect(periodoDoAtalho("30dias", "2026-12-21")).toEqual({ de: "2026-11-22", ate: "2026-12-21" });
  });

  it("na virada do ano, 30 dias voltam para dezembro", () => {
    expect(periodoDoAtalho("30dias", "2027-01-05")).toEqual({ de: "2026-12-07", ate: "2027-01-05" });
  });

  it("este mês vai do dia 1 até hoje", () => {
    expect(periodoDoAtalho("esteMes", "2026-12-21")).toEqual({ de: "2026-12-01", ate: "2026-12-21" });
  });

  it("mês passado é o mês inteiro, até em janeiro e depois de fevereiro", () => {
    expect(periodoDoAtalho("mesPassado", "2027-01-15")).toEqual({ de: "2026-12-01", ate: "2026-12-31" });
    expect(periodoDoAtalho("mesPassado", "2028-03-01")).toEqual({ de: "2028-02-01", ate: "2028-02-29" });
  });
});

describe("variação em relação ao período anterior", () => {
  it("arredonda para porcentagem inteira, com sinal", () => {
    expect(variacao(112, 100)).toBe("+12%");
    expect(variacao(95, 100)).toBe("−5%");
    expect(variacao(100.2, 100)).toBe("igual");
  });

  it("sem nada no período anterior, não há porcentagem", () => {
    expect(variacao(50, 0)).toBeNull();
  });

  it("dia curto", () => {
    expect(diaCurto("2026-12-05")).toBe("05/12");
  });
});
