import { API_URL, gravarSessao, repassarErro, type RespostaAutenticar } from "@/lib/sessao";

//Aceitar o convite: a API cria a conta (ou liga a conta existente) e devolve o token da empresa,
//que o Next guarda no cookie httpOnly. A pessoa já entra logada.
export async function POST(request: Request) {
  const { token, ...dados } = (await request.json()) as { token: string; nome?: string; senha: string };

  const resposta = await fetch(`${API_URL}/api/v1/convites/${encodeURIComponent(token)}/aceitar`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(dados),
  });

  if (!resposta.ok) return repassarErro(resposta);

  return Response.json(await gravarSessao((await resposta.json()) as RespostaAutenticar));
}
