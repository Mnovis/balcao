import { Suspense } from "react";
import { BotaoSair } from "@/components/BotaoSair";
import { MenuLateral } from "@/components/MenuLateral";
import { Providers } from "@/components/Providers";
import { obterSessao } from "@/lib/sessao";

async function Usuario() {
  const sessao = await obterSessao();
  if (!sessao) return null;

  return (
    <span className="text-sm text-muted-foreground">
      {sessao.nome} · <strong className="text-foreground">{sessao.empresa}</strong> · {sessao.perfil}
    </span>
  );
}

//O perfil decide se o item "Módulos" aparece
async function Menu() {
  const sessao = await obterSessao();
  return <MenuLateral perfil={sessao?.perfil} />;
}

export default function PainelLayout({ children }: LayoutProps<"/">) {
  return (
    <Providers>
      <div className="flex min-h-full flex-1 flex-col">
        <header className="flex items-center justify-between border-b px-6 py-3">
          <span className="font-semibold">Balcão</span>
          <div className="flex items-center gap-4">
            <Suspense>
              <Usuario />
            </Suspense>
            <BotaoSair />
          </div>
        </header>
        <div className="flex flex-1">
          <aside className="w-48 shrink-0 border-r p-3">
            <Suspense>
              <Menu />
            </Suspense>
          </aside>
          <main className="min-w-0 flex-1 p-6">{children}</main>
        </div>
      </div>
    </Providers>
  );
}
