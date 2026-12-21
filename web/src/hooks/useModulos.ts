"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

export type NomeModulo = "Pedidos" | "Estoque" | "Agenda" | "Financeiro" | "Relatorios";

//O nome que a pessoa lê (a API usa o nome do enum, sem acento)
export function nomeNaTela(modulo: NomeModulo): string {
  return modulo === "Relatorios" ? "Relatórios" : modulo;
}

export type Modulo = {
  modulo: NomeModulo;
  ativo: boolean;
};

const CHAVE = ["modulos"];

export function useModulos() {
  return useQuery({
    queryKey: CHAVE,
    queryFn: () => chamarApi<Modulo[]>("/api/v1/modulos"),
  });
}

//Diz se o módulo está ligado. Enquanto carrega, responde undefined (nem sim, nem não).
export function useModuloLigado(nome: NomeModulo): boolean | undefined {
  const modulos = useModulos();
  return modulos.data?.find((m) => m.modulo === nome)?.ativo;
}

//Liga ou desliga. Depois, a lista de módulos recarrega e o menu se ajusta sozinho.
export function useAlterarModulo() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ modulo, ativo }: Modulo) =>
      chamarApi<Modulo>(`/api/v1/modulos/${modulo.toLowerCase()}`, "PUT", { ativo }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}
