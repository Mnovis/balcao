import { cookies } from "next/headers";

//Cookie com o JWT. É httpOnly: o JavaScript da página não consegue ler,
//então um script malicioso não tem como roubar o token.
export const COOKIE_TOKEN = "balcao_token";

//Cookie com o nome da pessoa, a empresa e o papel, para o topo do painel e para esconder botões.
export const COOKIE_SESSAO = "balcao_sessao";

export type EmpresaDaSessao = {
  empresaId: string;
  empresa: string;
  perfil: string;
};

export type Sessao = {
  nome: string;
  empresaId: string;
  empresa: string;
  perfil: string;
  //Todas as empresas da pessoa: com mais de uma, o topo mostra a troca de empresa
  empresas: EmpresaDaSessao[];
};

//Resposta da API no login, na troca de empresa e no aceite do convite.
//Com várias empresas e nenhuma escolhida, accessToken vem nulo e só a lista interessa.
export type RespostaAutenticar = {
  nome: string;
  empresaId: string | null;
  empresa: string | null;
  perfil: string | null;
  dataHoraExpiracao: string | null;
  accessToken: string | null;
  empresas: EmpresaDaSessao[];
};

export const API_URL = process.env.API_URL ?? "http://localhost:5228";

export async function obterSessao(): Promise<Sessao | null> {
  const valor = (await cookies()).get(COOKIE_SESSAO)?.value;
  if (!valor) return null;

  try {
    const sessao = JSON.parse(valor) as Sessao;
    return { ...sessao, empresas: sessao.empresas ?? [] }; //cookie antigo, de antes da lista de empresas
  } catch {
    return null;
  }
}

//Guarda o token e a sessão em cookies httpOnly que vencem junto com o token
export async function gravarSessao(dados: RespostaAutenticar): Promise<Sessao> {
  const sessao: Sessao = {
    nome: dados.nome,
    //O administrador da plataforma entra sem empresa
    empresaId: dados.empresaId ?? "",
    empresa: dados.empresa ?? "Plataforma",
    perfil: dados.perfil!,
    empresas: dados.empresas,
  };

  const opcoes = {
    httpOnly: true,
    secure: process.env.NODE_ENV === "production", //só HTTPS quando estiver no ar
    sameSite: "lax" as const, //outro site não consegue usar o cookie para chamar a API
    path: "/",
    expires: new Date(dados.dataHoraExpiracao!), //o cookie vence junto com o token
  };

  const cookieStore = await cookies();
  cookieStore.set(COOKIE_TOKEN, dados.accessToken!, opcoes);
  cookieStore.set(COOKIE_SESSAO, JSON.stringify(sessao), opcoes);

  return sessao;
}

//Repassa a resposta de erro da API do jeito que veio
export async function repassarErro(resposta: Response): Promise<Response> {
  return new Response(await resposta.text(), {
    status: resposta.status,
    headers: { "Content-Type": "application/json" },
  });
}
