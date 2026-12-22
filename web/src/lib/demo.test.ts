import { describe, expect, it } from "vitest";
import { EMPRESAS_DE_DEMO, ehEmailDeDemo } from "./demo";

describe("entrar como demo", () => {
  it("aceita os quatro Donos de exemplo", () => {
    expect(EMPRESAS_DE_DEMO.map((demo) => ehEmailDeDemo(demo.email))).toEqual([true, true, true, true]);
  });

  it("recusa qualquer outra conta, até as dos exemplos com outro papel e a do administrador", () => {
    for (const email of ["admin@balcao.test", "gerente@tijolo.test", "alguem@empresa.com.br", "DONO@TIJOLO.TEST", ""]) {
      expect(ehEmailDeDemo(email)).toBe(false);
    }
    expect(ehEmailDeDemo(undefined)).toBe(false);
    expect(ehEmailDeDemo({ email: "dono@tijolo.test" })).toBe(false);
  });
});
