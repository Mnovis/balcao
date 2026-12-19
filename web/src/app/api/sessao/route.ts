import { cookies } from "next/headers";
import { API_URL, COOKIE_SESSAO, COOKIE_TOKEN, type Sessao } from "@/lib/sessao";

type RespostaAutenticar = {
  nome: string;
  empresa: string;
  perfil: string;
  dataHoraExpiracao: string;
  accessToken: string;
};

//Entrar: o Next chama a API, recebe o JWT e guarda num cookie httpOnly.
//O navegador recebe só o nome e a empresa, nunca o token.
export async function POST(request: Request) {
  const resposta = await fetch(`${API_URL}/api/v1/usuarios/autenticar`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: await request.text(),
  });

  if (!resposta.ok) {
    return new Response(await resposta.text(), {
      status: resposta.status,
      headers: { "Content-Type": "application/json" },
    });
  }

  const dados = (await resposta.json()) as RespostaAutenticar;
  const sessao: Sessao = { nome: dados.nome, empresa: dados.empresa, perfil: dados.perfil };

  const opcoes = {
    httpOnly: true,
    secure: process.env.NODE_ENV === "production", //só HTTPS quando estiver no ar
    sameSite: "lax" as const, //outro site não consegue usar o cookie para chamar a API
    path: "/",
    expires: new Date(dados.dataHoraExpiracao), //o cookie vence junto com o token
  };

  const cookieStore = await cookies();
  cookieStore.set(COOKIE_TOKEN, dados.accessToken, opcoes);
  cookieStore.set(COOKIE_SESSAO, JSON.stringify(sessao), opcoes);

  return Response.json(sessao);
}

//Sair: apaga os cookies
export async function DELETE() {
  const cookieStore = await cookies();
  cookieStore.delete(COOKIE_TOKEN);
  cookieStore.delete(COOKIE_SESSAO);

  return new Response(null, { status: 204 });
}
