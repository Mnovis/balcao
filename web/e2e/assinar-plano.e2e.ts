import { expect, test } from "@playwright/test";

//Com a chave de teste do Stripe no ambiente (E2E_STRIPE=1), o botão abre a página de pagamento do Stripe.
//Sem ela, a API responde 503 e a tela explica. O pagamento em si é provado pelos testes do webhook.
const comStripe = process.env.E2E_STRIPE === "1";

test("assinar o plano: a Chave Certa no Grátis chega ao pagamento do Pro", async ({ page }) => {
  //Pelo botão de demonstração da tela de login
  await page.goto("/entrar");
  await page.getByRole("button", { name: /Chave Certa/ }).click();
  await expect(page).not.toHaveURL(/\/entrar/);

  await page.goto("/modulos");
  await expect(page.getByText("2 de 2")).toBeVisible();

  await page.getByRole("link", { name: "Assine o Pro" }).click();
  await expect(page).toHaveURL(/\/plano/);
  await expect(page.getByText("Grátis", { exact: true })).toBeVisible();

  await page.getByRole("button", { name: "Assinar o Pro" }).click();

  if (comStripe) {
    await expect(page).toHaveURL(/checkout\.stripe\.com/, { timeout: 30_000 });
  } else {
    await expect(page.getByText(/falta a chave do Stripe/)).toBeVisible();
  }
});
