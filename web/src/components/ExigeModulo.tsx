"use client";

import Link from "next/link";
import { type NomeModulo, useModuloLigado } from "@/hooks/useModulos";

//Mostra a página só com o módulo ligado. Desligado, explica o motivo em vez de mostrar uma tela vazia.
export function ExigeModulo({ modulo, children }: { modulo: NomeModulo; children: React.ReactNode }) {
  const ligado = useModuloLigado(modulo);

  if (ligado === undefined) return <p className="text-muted-foreground">Carregando...</p>;

  if (!ligado) {
    return (
      <div className="mx-auto max-w-xl rounded-lg border border-dashed p-8 text-center">
        <h1 className="text-lg font-semibold">O módulo {modulo} está desligado</h1>
        <p className="mt-2 text-sm text-muted-foreground">
          O Dono da empresa pode ligar em <Link href="/modulos" className="underline">Módulos</Link>.
        </p>
      </div>
    );
  }

  return children;
}
