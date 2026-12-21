import { cookies } from "next/headers";
import { API_URL, COOKIE_SESSAO, COOKIE_TOKEN } from "@/lib/sessao";

//Repasse: o navegador chama /api/v1/clientes no próprio Next, e o Next chama a API
//com o token do cookie no cabeçalho Authorization. O token nunca passa pelo navegador.
async function repassar(request: Request, { params }: RouteContext<"/api/[...caminho]">) {
  const { caminho } = await params;
  const { search } = new URL(request.url);
  const destino = `${API_URL}/api/${caminho.map(encodeURIComponent).join("/")}${search}`;

  const cookieStore = await cookies();
  const token = cookieStore.get(COOKIE_TOKEN)?.value;

  const headers = new Headers({ Accept: "application/json" });
  const contentType = request.headers.get("Content-Type");
  if (contentType) headers.set("Content-Type", contentType);
  if (token) headers.set("Authorization", `Bearer ${token}`);

  const temCorpo = request.method !== "GET" && request.method !== "HEAD";
  const resposta = await fetch(destino, {
    method: request.method,
    headers,
    body: temCorpo ? await request.text() : undefined,
  });

  //Token vencido ou inválido: apaga o login, e a próxima navegação vai para /entrar
  if (resposta.status === 401 && token) {
    cookieStore.delete(COOKIE_TOKEN);
    cookieStore.delete(COOKIE_SESSAO);
  }

  const corpo = resposta.status === 204 ? null : await resposta.arrayBuffer();
  const headersDaResposta = new Headers({
    "Content-Type": resposta.headers.get("Content-Type") ?? "application/json",
  });
  //O CSV vem com o nome do arquivo nesse cabeçalho: sem ele, o download sairia com o nome da rota
  const anexo = resposta.headers.get("Content-Disposition");
  if (anexo) headersDaResposta.set("Content-Disposition", anexo);

  return new Response(corpo, { status: resposta.status, headers: headersDaResposta });
}

export { repassar as GET, repassar as POST, repassar as PUT, repassar as PATCH, repassar as DELETE };
