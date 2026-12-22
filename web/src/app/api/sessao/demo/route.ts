import { ehEmailDeDemo } from "@/lib/demo";
import { API_URL, gravarSessao, repassarErro, type RespostaAutenticar } from "@/lib/sessao";

//A senha dos exemplos fica no servidor do Next. Sem ela, o botão de demonstração não aparece.
const senhaDosExemplos = () => process.env.SENHA_DOS_EXEMPLOS;

//A tela de login pergunta se mostra os botões, e se avisa que os dados voltam ao início todo dia
export async function GET() {
  return Response.json({ ativa: Boolean(senhaDosExemplos()), renovaTodoDia: process.env.DEMO_ATIVA === "true" });
}

//Entrar como o Dono de uma empresa de exemplo: o navegador manda só o email, da lista fixa
export async function POST(request: Request) {
  const senha = senhaDosExemplos();
  if (!senha) return Response.json({ mensagem: "A demonstração não está ligada." }, { status: 404 });

  const { email } = (await request.json().catch(() => ({}))) as { email?: unknown };
  if (!ehEmailDeDemo(email)) return Response.json({ mensagem: "Empresa de demonstração inválida." }, { status: 400 });

  const resposta = await fetch(`${API_URL}/api/v1/usuarios/autenticar`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email, senha }),
  });

  if (!resposta.ok) return repassarErro(resposta);

  return Response.json(await gravarSessao((await resposta.json()) as RespostaAutenticar));
}
