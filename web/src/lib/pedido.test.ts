import { describe, expect, it } from "vitest";
import { podeCancelar, podeConverter, proximoStatus, totalDoItem, totalDoPedido } from "./pedido";

describe("totalDoItem", () => {
  it("multiplica quantidade por preço", () => {
    expect(totalDoItem(1.5, 39.9)).toBe(59.85);
    expect(totalDoItem(2, 3.5)).toBe(7);
  });

  it("arredonda os centavos como a API", () => {
    expect(totalDoItem(0.125, 10.2)).toBe(1.28); //1,275 vira 1,28
    expect(totalDoItem(0.333, 10)).toBe(3.33);
  });

  it("não sofre com o erro de ponto flutuante do JavaScript", () => {
    expect(0.1 * 3).not.toBe(0.3); //o problema que a função evita
    expect(totalDoItem(3, 0.1)).toBe(0.3);
    expect(totalDoItem(1.005, 1)).toBe(1.01);
  });
});

describe("totalDoPedido", () => {
  it("soma os itens já arredondados", () => {
    const itens = [
      { quantidade: 1.5, precoUnitario: 39.9 },
      { quantidade: 2, precoUnitario: 3.5 },
    ];
    expect(totalDoPedido(itens)).toBe(66.85);
  });

  it("é zero sem itens", () => {
    expect(totalDoPedido([])).toBe(0);
  });
});

describe("status", () => {
  it("avança de recebido até entregue", () => {
    expect(proximoStatus("Recebido")).toBe("EmPreparo");
    expect(proximoStatus("EmPreparo")).toBe("Pronto");
    expect(proximoStatus("Pronto")).toBe("Entregue");
  });

  it("não avança orçamento aberto, entregue nem cancelado", () => {
    expect(proximoStatus("Aberto")).toBeNull();
    expect(proximoStatus("Entregue")).toBeNull();
    expect(proximoStatus("Cancelado")).toBeNull();
  });

  it("cancela só antes da entrega", () => {
    expect(podeCancelar("Pronto")).toBe(true);
    expect(podeCancelar("Aberto")).toBe(true);
    expect(podeCancelar("Entregue")).toBe(false);
    expect(podeCancelar("Cancelado")).toBe(false);
  });

  it("converte só orçamento aberto", () => {
    expect(podeConverter("Orcamento", "Aberto")).toBe(true);
    expect(podeConverter("Orcamento", "Cancelado")).toBe(false);
    expect(podeConverter("Pedido", "Recebido")).toBe(false);
  });
});
