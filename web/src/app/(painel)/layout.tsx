import { Suspense } from "react";
import { BotaoSair } from "@/components/BotaoSair";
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

export default function PainelLayout({ children }: LayoutProps<"/">) {
  return (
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
      <main className="flex-1 p-6">
        <Providers>{children}</Providers>
      </main>
    </div>
  );
}
