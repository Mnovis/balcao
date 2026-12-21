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
  ativo: boolean; //ligado e valendo no plano
  bloqueadoPeloPlano: boolean; //o Dono ligou, mas passa do limite do Grátis
};

const CHAVE = ["modulos"];

//enabled: falso para o administrador da plataforma, que não tem empresa (e módulos)
export function useModulos(enabled = true) {
  return useQuery({
    queryKey: CHAVE,
    queryFn: () => chamarApi<Modulo[]>("/api/v1/modulos"),
    enabled,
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
    mutationFn: ({ modulo, ativo }: Pick<Modulo, "modulo" | "ativo">) =>
      chamarApi<Modulo>(`/api/v1/modulos/${modulo.toLowerCase()}`, "PUT", { ativo }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
    onError: () => queryClient.invalidateQueries({ queryKey: CHAVE }), //o switch volta ao que a API diz
  });
}
