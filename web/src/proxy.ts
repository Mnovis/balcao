import { NextResponse, type NextRequest } from "next/server";
import { ehAdministrador, podeVerRelatorios } from "@/lib/permissoes";
import { COOKIE_SESSAO, COOKIE_TOKEN } from "@/lib/sessao";

const TELAS_PUBLICAS = ["/entrar", "/criar-conta", "/esqueci-senha"];

//Telas de link de e-mail: abrem com ou sem login (quem já tem conta pode estar logado em outra empresa)
const TELAS_DE_LINK = ["/convite/", "/redefinir-senha/"];

//Roda antes de cada página: quem não entrou vai para /entrar,
//e quem já entrou não precisa ver as telas de login de novo
export function proxy(request: NextRequest) {
  const caminho = request.nextUrl.pathname;
  if (TELAS_DE_LINK.some((inicio) => caminho.startsWith(inicio))) return NextResponse.next();

  const logado = request.cookies.has(COOKIE_TOKEN);
  const telaPublica = TELAS_PUBLICAS.includes(caminho);

  if (!logado && !telaPublica) {
    return NextResponse.redirect(new URL("/entrar", request.url));
  }

  //A tela inicial depende do papel: Dono e Gerente caem no painel, o Atendente nos clientes,
  //e o administrador da plataforma na lista de empresas
  if (logado && (telaPublica || caminho === "/")) {
    return NextResponse.redirect(new URL(telaInicial(request), request.url));
  }

  return NextResponse.next();
}

function telaInicial(request: NextRequest): string {
  try {
    const sessao = JSON.parse(request.cookies.get(COOKIE_SESSAO)?.value ?? "{}") as { perfil?: string };
    if (ehAdministrador(sessao.perfil)) return "/admin";
    return podeVerRelatorios(sessao.perfil) ? "/painel" : "/clientes";
  } catch {
    return "/clientes"; //cookie estragado: a tela de clientes serve a todos os papéis
  }
}

export const config = {
  //Não passa pelas rotas de API nem pelos arquivos estáticos
  matcher: ["/((?!api|_next|favicon.ico|.*\\..*).*)"],
};
