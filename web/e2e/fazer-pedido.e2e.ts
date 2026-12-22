import { expect, test, type Page } from "@playwright/test";
import { entrar } from "./apoio";

const REFRIGERANTE = "Refrigerante lata 350 ml";

//O saldo do produto na tela de Produtos, como a pessoa lê ("22 un")
async function saldo(page: Page): Promise<number> {
  await page.goto("/produtos");
  const linha = page.getByRole("row", { name: new RegExp(REFRIGERANTE) });
  const texto = await linha.getByText(/^\d+ un/).innerText();
  return Number(texto.split(" ")[0]);
}

test("fazer um pedido: a Atendente da Tijolo vende e o estoque baixa", async ({ page }) => {
  await entrar(page, "atendente@tijolo.test");
  const antes = await saldo(page);

  await page.goto("/pedidos");
  await page.getByRole("button", { name: "Novo" }).click();
  const produto = page.getByRole("combobox", { name: "Produto" });
  await produto.selectOption({ label: (await produto.getByRole("option", { name: new RegExp(REFRIGERANTE) }).innerText()).trim() });
  await page.getByRole("spinbutton", { name: "Quantidade" }).fill("2");
  await expect(page.getByText("Total: R$ 12,00")).toBeVisible();
  await page.getByRole("button", { name: "Salvar" }).click();
  await expect(page.getByText("Pedido registrado.")).toBeVisible();

  //O pedido e a baixa gravam juntos: o saldo já caiu 2
  expect(await saldo(page)).toBe(antes - 2);
});
