"use client";

import Link from "next/link";
import { type NomeModulo, useModulos } from "@/hooks/useModulos";

//Mostra a página se pelo menos um dos módulos estiver ligado.
//Desligados, explica o motivo em vez de mostrar uma tela vazia.
export function ExigeModulo({ modulos, children }: { modulos: NomeModulo[]; children: React.ReactNode }) {
  const lista = useModulos();

  if (lista.isPending) return <p className="text-muted-foreground">Carregando...</p>;

  const ligado = lista.data?.some((m) => modulos.includes(m.modulo) && m.ativo);

  if (!ligado) {
    return (
      <div className="mx-auto max-w-xl rounded-lg border border-dashed p-8 text-center">
        <h1 className="text-lg font-semibold">
          {modulos.length === 1 ? `O módulo ${modulos[0]} está desligado` : `Os módulos ${modulos.join(" e ")} estão desligados`}
        </h1>
        <p className="mt-2 text-sm text-muted-foreground">
          O Dono da empresa pode ligar em <Link href="/modulos" className="underline">Módulos</Link>.
        </p>
      </div>
    );
  }

  return children;
}
