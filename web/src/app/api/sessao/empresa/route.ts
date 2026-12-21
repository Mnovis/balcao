import { cookies } from "next/headers";
import { API_URL, COOKIE_TOKEN, gravarSessao, repassarErro, type RespostaAutenticar } from "@/lib/sessao";

//Trocar de empresa: a API confere que a pessoa faz parte dela e devolve um token novo
export async function POST(request: Request) {
  const token = (await cookies()).get(COOKIE_TOKEN)?.value;

  const resposta = await fetch(`${API_URL}/api/v1/usuarios/trocar-empresa`, {
    method: "POST",
    headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` },
    body: await request.text(),
  });

  if (!resposta.ok) return repassarErro(resposta);

  return Response.json(await gravarSessao((await resposta.json()) as RespostaAutenticar));
}
