import { describe, expect, it } from "vitest";
import {
  podeEditarEstoque,
  podeEditarFinanceiro,
  podeEditarRecursos,
  podeGerenciarEquipe,
  podeGerenciarModulos,
  podeRemover,
  podeVerRelatorios,
} from "./permissoes";

describe("permissões por papel (mesma tabela da API)", () => {
  it("Dono e Gerente editam estoque, recursos, financeiro e equipe; o Atendente só consulta", () => {
    expect(["Dono", "Gerente", "Atendente"].map(podeEditarEstoque)).toEqual([true, true, false]);
    expect(["Dono", "Gerente", "Atendente"].map(podeGerenciarEquipe)).toEqual([true, true, false]);
    expect(["Dono", "Gerente", "Atendente"].map(podeEditarRecursos)).toEqual([true, true, false]);
    expect(["Dono", "Gerente", "Atendente"].map(podeEditarFinanceiro)).toEqual([true, true, false]);
    expect(["Dono", "Gerente", "Atendente"].map(podeVerRelatorios)).toEqual([true, true, false]);
  });

  it("só o Dono mexe nos módulos", () => {
    expect(["Dono", "Gerente", "Atendente"].map(podeGerenciarModulos)).toEqual([true, false, false]);
  });

  it("sem sessão, nada é permitido", () => {
    expect(podeEditarEstoque(undefined)).toBe(false);
    expect(podeRemover(undefined, "Atendente")).toBe(false);
  });

  it.each([
    ["Dono", "Gerente", true],
    ["Dono", "Atendente", true],
    ["Dono", "Dono", false],
    ["Gerente", "Atendente", true],
    ["Gerente", "Gerente", false],
    ["Gerente", "Dono", false],
    ["Atendente", "Atendente", false],
  ])("%s remove %s: %s", (quem, removido, pode) => {
    expect(podeRemover(quem, removido)).toBe(pode);
  });
});
