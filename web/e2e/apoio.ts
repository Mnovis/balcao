import { expect, type Page } from "@playwright/test";

//Senha dos exemplos: valor de teste, o mesmo do .env.example
export const SENHA_DOS_EXEMPLOS = process.env.SENHA_DOS_EXEMPLOS ?? "Balcao@2026";

export async function entrar(page: Page, email: string, senha = SENHA_DOS_EXEMPLOS) {
  await page.goto("/entrar");
  await page.getByLabel("Email").fill(email);
  await page.getByLabel("Senha").fill(senha);
  await page.getByRole("button", { name: "Entrar", exact: true }).click();
  await expect(page).not.toHaveURL(/\/entrar/);
}

//O menu lateral: os links que a pessoa vê
export function menu(page: Page) {
  return page.getByRole("navigation");
}
