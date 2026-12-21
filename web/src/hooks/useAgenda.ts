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

export type StatusAgendamento = "Marcado" | "Concluido" | "Cancelado";

export const NOMES_STATUS_AGENDAMENTO: Record<StatusAgendamento, string> = {
  Marcado: "Marcado",
  Concluido: "Concluído",
  Cancelado: "Cancelado",
};

//Datas em UTC (ISO): a tela converte para Brasília com lib/datas
export type Agendamento = {
  id: string;
  clienteId: string;
  clienteNome: string;
  recursoId: string;
  recursoNome: string;
  inicio: string;
  fim: string;
  observacoes: string | null;
  status: StatusAgendamento;
  dataCadastro: string;
};

export type AgendamentoRequest = {
  clienteId: string;
  recursoId: string;
  inicio: string;
  fim: string;
  observacoes: string;
};

const CHAVE_AGENDAMENTOS = ["agendamentos"];

//Horários do período [de, ate), de um recurso ou de todos
export function useAgendamentos(de: string, ate: string, recursoId: string) {
  const filtro = new URLSearchParams({ de, ate });
  if (recursoId) filtro.set("recursoId", recursoId);

  return useQuery({
    queryKey: [...CHAVE_AGENDAMENTOS, de, ate, recursoId],
    queryFn: () => chamarApi<Agendamento[]>(`/api/v1/agendamentos?${filtro}`),
  });
}

//Marca (sem id) ou remarca (com id). Depois, a semana recarrega sozinha.
export function useSalvarAgendamento() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, dados }: { id?: string; dados: AgendamentoRequest }) =>
      id
        ? chamarApi<Agendamento>(`/api/v1/agendamentos/${id}`, "PUT", dados)
        : chamarApi<Agendamento>("/api/v1/agendamentos", "POST", dados),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE_AGENDAMENTOS }),
  });
}

export function useAlterarStatusAgendamento() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, acao }: { id: string; acao: "concluir" | "cancelar" }) =>
      chamarApi<Agendamento>(`/api/v1/agendamentos/${acao}/${id}`, "PATCH"),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE_AGENDAMENTOS }),
  });
}
