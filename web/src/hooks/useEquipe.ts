"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

export type Membro = {
  usuarioId: string;
  nome: string;
  email: string;
  perfil: string;
  desde: string;
};

export type Convite = {
  id: string;
  email: string;
  perfil: string;
  dataCadastro: string;
  expiraEm: string;
};

export type Equipe = {
  membros: Membro[];
  convites: Convite[];
};

const CHAVE = ["equipe"];

export function useEquipe() {
  return useQuery({
    queryKey: CHAVE,
    queryFn: () => chamarApi<Equipe>("/api/v1/equipe"),
  });
}

//A API grava o convite e põe o e-mail na fila; a lista de convites recarrega sozinha
export function useConvidar() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (dados: { email: string; perfil: string }) => chamarApi<Convite>("/api/v1/convites", "POST", dados),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}

export function useCancelarConvite() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => chamarApi<Convite>(`/api/v1/convites/cancelar/${id}`, "PATCH"),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}

export function useRemoverMembro() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (usuarioId: string) => chamarApi<Membro>(`/api/v1/equipe/${usuarioId}`, "DELETE"),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}
