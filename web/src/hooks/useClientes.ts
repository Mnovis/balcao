"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

export type Cliente = {
  id: string;
  nome: string;
  telefone: string | null;
  email: string | null;
  observacoes: string | null;
  dataCadastro: string;
};

//Sem id e sem empresa: o id vem na URL e a empresa vem do token, na API
export type ClienteRequest = {
  nome: string;
  telefone: string;
  email: string;
  observacoes: string;
};

const CHAVE = ["clientes"];

export function useClientes() {
  return useQuery({
    queryKey: CHAVE,
    queryFn: () => chamarApi<Cliente[]>("/api/v1/clientes"),
  });
}

//Cria (sem id) ou atualiza (com id). Depois de salvar, a lista recarrega sozinha.
export function useSalvarCliente() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, dados }: { id?: string; dados: ClienteRequest }) =>
      id
        ? chamarApi<Cliente>(`/api/v1/clientes/${id}`, "PUT", dados)
        : chamarApi<Cliente>("/api/v1/clientes", "POST", dados),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}

export function useExcluirCliente() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => chamarApi<Cliente>(`/api/v1/clientes/${id}`, "DELETE"),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}
