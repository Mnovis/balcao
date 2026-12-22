import { expect, test } from "@playwright/test";
import { menu } from "./apoio";

test("criar a empresa: o Dono cai em Módulos, liga 2 e o menu aparece", async ({ page }) => {
  const email = `dono-${Date.now()}@e2e.test`;

  await page.goto("/criar-conta");
  await page.getByLabel("Nome da empresa").fill("Padaria do Teste");
  await page.getByLabel("Segmento").fill("Padaria");
  await page.getByLabel("Seu nome").fill("Dona da Padaria");
  await page.getByLabel("Email").fill(email);
  await page.getByLabel("Senha").fill("Padaria@2026");
  await page.getByRole("button", { name: "Criar conta" }).click();

  //A conta nasce no Grátis com tudo desligado: o primeiro passo é escolher os módulos
  await expect(page).toHaveURL(/\/modulos/);
  await expect(menu(page).getByRole("link", { name: "Pedidos" })).toHaveCount(0);

  await page.getByRole("switch", { name: "Ligar Pedidos" }).click();
  await expect(menu(page).getByRole("link", { name: "Pedidos" })).toBeVisible();
  await page.getByRole("switch", { name: "Ligar Agenda" }).click();
  await expect(menu(page).getByRole("link", { name: "Agenda" })).toBeVisible();
  await expect(page.getByText("2 de 2")).toBeVisible();

  //O terceiro passa do limite do Grátis
  await page.getByRole("switch", { name: "Ligar Financeiro" }).click();
  await expect(page.getByText("O plano Grátis permite 2 módulos. Assine o Pro para ligar mais.")).toBeVisible();
  await expect(menu(page).getByRole("link", { name: "Financeiro" })).toHaveCount(0);
});
