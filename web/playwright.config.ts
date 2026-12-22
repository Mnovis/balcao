import { defineConfig, devices } from "@playwright/test";

//Testes de ponta a ponta: um navegador de verdade clicando no sistema inteiro (docker compose).
//Os arquivos terminam em .e2e.ts para o Vitest não pegar.
export default defineConfig({
  testDir: "./e2e",
  testMatch: "**/*.e2e.ts",
  //Um fluxo por vez: todos usam o mesmo banco do compose
  workers: 1,
  fullyParallel: false,
  retries: process.env.CI ? 1 : 0,
  timeout: 60_000,
  reporter: process.env.CI ? [["list"], ["html", { open: "never" }]] : "list",
  use: {
    baseURL: process.env.E2E_URL ?? "http://localhost:3000",
    locale: "pt-BR",
    timezoneId: "America/Sao_Paulo",
    trace: "retain-on-failure",
    //GRAVAR=1 grava o vídeo de todos (é dele que sai o GIF do README); no resto, só o de quem falhou
    video: process.env.GRAVAR ? "on" : "retain-on-failure",
    //Na gravação, cada ação espera um pouco para o vídeo dar para acompanhar
    launchOptions: { slowMo: process.env.GRAVAR ? 500 : 0 },
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
});
