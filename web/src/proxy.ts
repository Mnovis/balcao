import { NextResponse, type NextRequest } from "next/server";
import { COOKIE_TOKEN } from "@/lib/sessao";

const TELAS_PUBLICAS = ["/entrar", "/criar-conta"];

//Roda antes de cada página: quem não entrou vai para /entrar,
//e quem já entrou não precisa ver as telas de login de novo
export function proxy(request: NextRequest) {
  const logado = request.cookies.has(COOKIE_TOKEN);
  const telaPublica = TELAS_PUBLICAS.includes(request.nextUrl.pathname);

  if (!logado && !telaPublica) {
    return NextResponse.redirect(new URL("/entrar", request.url));
  }

  if (logado && telaPublica) {
    return NextResponse.redirect(new URL("/clientes", request.url));
  }

  return NextResponse.next();
}

export const config = {
  //Não passa pelas rotas de API nem pelos arquivos estáticos
  matcher: ["/((?!api|_next|favicon.ico|.*\\..*).*)"],
};
