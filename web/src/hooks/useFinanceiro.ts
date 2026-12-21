"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

export type TipoLancamento = "Receita" | "Despesa";
export type SituacaoLancamento = "Pago" | "Aberto" | "Vencido";

export type Lancamento = {
  id: string;
  tipo: TipoLancamento;
  descricao: string;
  categoria: string;
  valor: number;
  vencimento: string; //"2026-12-10": dia do calendário, sem hora
  pagoEm: string | null;
  situacao: SituacaoLancamento; //calculada pela API no calendário de Brasília
  clienteId: string | null;
  clienteNome: string | null;
  pedidoId: string | null; //receita de um pedido: só muda pelo pedido
  dataCadastro: string;
};

export type LancamentoRequest = {
  tipo: TipoLancamento;
  descricao: string;
  categoria: string;
  valor: number;
  vencimento: string;
  clienteId: string | null;
};

export type ResumoDoMes = {
  mes: string;
  recebido: number;
  aReceber: number;
  aReceberVencido: number;
  pago: number;
  aPagar: number;
  aPagarVencido: number;
  saldo: number;
};

//Tudo do financeiro fica debaixo da mesma chave: qualquer gravação recarrega lista e resumo juntos
const CHAVE = ["financeiro"];

export function useLancamentos(mes: string, tipo: string, situacao: string) {
  const filtro = new URLSearchParams({ mes, tipo, situacao });

  return useQuery({
    queryKey: [...CHAVE, "lancamentos", mes, tipo, situacao],
    queryFn: () => chamarApi<Lancamento[]>(`/api/v1/lancamentos?${filtro}`),
  });
}

export function useResumoDoMes(mes: string) {
  return useQuery({
    queryKey: [...CHAVE, "resumo", mes],
    queryFn: () => chamarApi<ResumoDoMes>(`/api/v1/lancamentos/resumo?mes=${mes}`),
  });
}

//Cria (sem id) ou atualiza (com id)
export function useSalvarLancamento() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, dados }: { id?: string; dados: LancamentoRequest }) =>
      id
        ? chamarApi<Lancamento>(`/api/v1/lancamentos/${id}`, "PUT", dados)
        : chamarApi<Lancamento>("/api/v1/lancamentos", "POST", dados),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}

//Dar baixa (o dinheiro entrou ou saiu agora) ou excluir um lançamento em aberto
export function useAlterarLancamento() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, acao }: { id: string; acao: "pagar" | "excluir" }) =>
      acao === "pagar"
        ? chamarApi<Lancamento>(`/api/v1/lancamentos/pagar/${id}`, "PATCH")
        : chamarApi<Lancamento>(`/api/v1/lancamentos/${id}`, "DELETE"),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}

export type Mensalidade = {
  id: string;
  clienteId: string;
  clienteNome: string | null;
  descricao: string;
  valor: number;
  diaVencimento: number;
  ativa: boolean;
  dataCadastro: string;
};

export type MensalidadeRequest = {
  clienteId: string;
  descricao: string;
  valor: number;
  diaVencimento: number;
};

export function useMensalidades() {
  return useQuery({
    queryKey: [...CHAVE, "mensalidades"],
    queryFn: () => chamarApi<Mensalidade[]>("/api/v1/mensalidades"),
  });
}

//Cadastrar já gera o lançamento do primeiro mês, por isso recarrega o financeiro inteiro
export function useSalvarMensalidade() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, dados }: { id?: string; dados: MensalidadeRequest }) =>
      id
        ? chamarApi<Mensalidade>(`/api/v1/mensalidades/${id}`, "PUT", dados)
        : chamarApi<Mensalidade>("/api/v1/mensalidades", "POST", dados),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}

//Mensalidade não é apagada: é desativada, e os meses já lançados continuam no caixa
export function useAlterarSituacaoMensalidade() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, ativa }: { id: string; ativa: boolean }) =>
      chamarApi<Mensalidade>(`/api/v1/mensalidades/${ativa ? "ativar" : "desativar"}/${id}`, "PATCH"),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}
