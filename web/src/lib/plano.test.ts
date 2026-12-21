import { describe, expect, it } from "vitest";
import { continuarConferindo, usoDosModulos } from "./plano";

describe("conferência do pagamento", () => {
  it("confere enquanto não virou Pro e ainda não passaram 30 segundos", () => {
    expect(continuarConferindo("Gratis", 0, 2000)).toBe(true);
    expect(continuarConferindo("Gratis", 0, 29999)).toBe(true);
    expect(continuarConferindo(undefined, 0, 0)).toBe(true);
  });

  it("para quando o Pro chega ou quando o tempo acaba", () => {
    expect(continuarConferindo("Pro", 0, 2000)).toBe(false);
    expect(continuarConferindo("Gratis", 0, 30000)).toBe(false);
  });
});

describe("uso dos módulos", () => {
  const modulo = (ativo: boolean, bloqueadoPeloPlano = false) => ({
    ativo,
    bloqueadoPeloPlano,
  });

  it("no Grátis conta só os que valem, não os bloqueados", () => {
    expect(usoDosModulos([modulo(true), modulo(true), modulo(false, true), modulo(false)], 2)).toBe("2 de 2");
    expect(usoDosModulos([modulo(false), modulo(false)], 2)).toBe("0 de 2");
  });

  it("no Pro não mostra conta", () => {
    expect(usoDosModulos([modulo(true), modulo(true), modulo(true)], null)).toBeNull();
  });
});
