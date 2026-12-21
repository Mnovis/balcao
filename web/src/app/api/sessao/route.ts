import { cookies } from "next/headers";
import { API_URL, COOKIE_SESSAO, COOKIE_TOKEN, gravarSessao, obterSessao, repassarErro, type RespostaAutenticar } from "@/lib/sessao";

//Quem está logado: nome, empresa e papel (o navegador nunca recebe o token)
export async function GET() {
  const sessao = await obterSessao();
  return sessao ? Response.json(sessao) : Response.json({ mensagem: "Entre de novo." }, { status: 401 });
}

//Entrar: o Next chama a API, recebe o JWT e guarda num cookie httpOnly.
//Quem está em várias empresas recebe a lista primeiro e manda de novo com o empresaId escolhido.
export async function POST(request: Request) {
  const resposta = await fetch(`${API_URL}/api/v1/usuarios/autenticar`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: await request.text(),
  });

  if (!resposta.ok) return repassarErro(resposta);

  const dados = (await resposta.json()) as RespostaAutenticar;

  if (!dados.accessToken) {
    return Response.json({ escolherEmpresa: true, empresas: dados.empresas });
  }

  return Response.json(await gravarSessao(dados));
}

//Sair: apaga os cookies
export async function DELETE() {
  const cookieStore = await cookies();
  cookieStore.delete(COOKIE_TOKEN);
  cookieStore.delete(COOKIE_SESSAO);

  return new Response(null, { status: 204 });
}
