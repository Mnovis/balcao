import { cookies } from "next/headers";

//Cookie com o JWT. É httpOnly: o JavaScript da página não consegue ler,
//então um script malicioso não tem como roubar o token.
export const COOKIE_TOKEN = "balcao_token";

//Cookie com o nome da pessoa e da empresa, só para mostrar no topo do painel.
export const COOKIE_SESSAO = "balcao_sessao";

export type Sessao = {
  nome: string;
  empresa: string;
  perfil: string;
};

export const API_URL = process.env.API_URL ?? "http://localhost:5228";

export async function obterSessao(): Promise<Sessao | null> {
  const valor = (await cookies()).get(COOKIE_SESSAO)?.value;
  if (!valor) return null;

  try {
    return JSON.parse(valor) as Sessao;
  } catch {
    return null;
  }
}
