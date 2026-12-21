"use client";

import { useQuery } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";
import type { Sessao } from "@/lib/sessao";

//Quem está logado (nome, empresa, papel), lido do cookie pelo Next. Muda só no login e na troca de empresa.
export function useSessao() {
  return useQuery({
    queryKey: ["sessao"],
    queryFn: () => chamarApi<Sessao>("/api/sessao"),
    staleTime: Infinity,
  });
}
