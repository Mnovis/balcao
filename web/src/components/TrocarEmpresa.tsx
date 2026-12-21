"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { toast } from "sonner";
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select";
import { mensagensDeErro, postJson } from "@/lib/api";
import type { Sessao } from "@/lib/sessao";

//Para quem está em mais de uma empresa: troca sem digitar a senha de novo.
//Cada empresa tem o seu papel, então o menu e os botões mudam junto.
export function TrocarEmpresa({ sessao }: { sessao: Sessao }) {
  const router = useRouter();
  const queryClient = useQueryClient();
  const [trocando, setTrocando] = useState(false);

  async function trocar(empresaId: string) {
    setTrocando(true);
    try {
      const resposta = await postJson("/api/sessao/empresa", { empresaId });
      if (!resposta.ok) {
        toast.error((await mensagensDeErro(resposta)).join(" "));
        return;
      }

      //Os dados em memória eram da outra empresa: descarta tudo
      queryClient.clear();
      router.replace("/"); //a tela inicial escolhe pelo papel
      router.refresh();
    } finally {
      setTrocando(false);
    }
  }

  return (
    <NativeSelect
      size="sm"
      aria-label="Empresa"
      value={sessao.empresaId}
      disabled={trocando}
      onChange={(evento) => trocar(evento.target.value)}
    >
      {sessao.empresas.map((empresa) => (
        <NativeSelectOption key={empresa.empresaId} value={empresa.empresaId}>
          {empresa.empresa} ({empresa.perfil})
        </NativeSelectOption>
      ))}
    </NativeSelect>
  );
}
