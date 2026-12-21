"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

export type TipoRecurso = "Profissional" | "Sala" | "Imovel";

export const NOMES_TIPO_RECURSO: Record<TipoRecurso, string> = {
  Profissional: "Profissional",
  Sala: "Sala",
  Imovel: "Imóvel",
};

export type Recurso = {
  id: string;
  nome: string;
  tipo: TipoRecurso;
  ativo: boolean;
  dataCadastro: string;
};

export type RecursoRequest = {
  nome: string;
  tipo: TipoRecurso;
};

const CHAVE_RECURSOS = ["recursos"];

export function useRecursos() {
  return useQuery({
    queryKey: CHAVE_RECURSOS,
    queryFn: () => chamarApi<Recurso[]>("/api/v1/recursos"),
  });
}

//Cria (sem id) ou atualiza (com id). Depois de salvar, a lista recarrega sozinha.
export function useSalvarRecurso() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, dados }: { id?: string; dados: RecursoRequest }) =>
      id
        ? chamarApi<Recurso>(`/api/v1/recursos/${id}`, "PUT", dados)
        : chamarApi<Recurso>("/api/v1/recursos", "POST", dados),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE_RECURSOS }),
  });
}

//Recurso não é apagado: é desativado, porque horários antigos apontam para ele
export function useAlterarSituacaoRecurso() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, ativo }: { id: string; ativo: boolean }) =>
      chamarApi<Recurso>(`/api/v1/recursos/${ativo ? "ativar" : "desativar"}/${id}`, "PATCH"),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE_RECURSOS }),
  });
}
