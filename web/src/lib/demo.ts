//As empresas de exemplo que abrem pelo botão "Entrar como demo": sempre como o Dono.
//A senha fica só no servidor do Next (SENHA_DOS_EXEMPLOS); o navegador manda só qual empresa quer.
export const EMPRESAS_DE_DEMO = [
  { email: "dono@tijolo.test", empresa: "Tijolo", segmento: "Hamburgueria" },
  { email: "dona@anilha.test", empresa: "Anilha", segmento: "Academia" },
  { email: "dono@prumo.test", empresa: "Prumo", segmento: "Material de construção" },
  { email: "dona@chavecerta.test", empresa: "Chave Certa", segmento: "Imobiliária" },
] as const;

//Só os quatro Donos de exemplo: a rota nunca vira um jeito de entrar em outra conta (nem na do administrador)
export function ehEmailDeDemo(email: unknown): email is string {
  return typeof email === "string" && EMPRESAS_DE_DEMO.some((demo) => demo.email === email);
}
