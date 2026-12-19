"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

export type Produto = {
  id: string;
  nome: string;
  sku: string | null;
  preco: number;
  custo: number | null;
  unidade: string;
  estoqueMinimo: number;
  controlaEstoque: boolean;
  ativo: boolean;
  dataCadastro: string;
  saldo: number | null; //nulo quando o produto não controla estoque
  estoqueBaixo: boolean;
};

export type ProdutoRequest = {
  nome: string;
  sku: string;
  preco: number;
  custo: number | null;
  unidade: string;
  estoqueMinimo: number;
  controlaEstoque: boolean;
};

export type TipoMovimento = "Entrada" | "Saida" | "Ajuste";

export type Movimento = {
  id: string;
  tipo: TipoMovimento;
  quantidade: number; //com sinal: saída negativa
  motivo: string | null;
  pedidoId: string | null;
  dataCadastro: string;
  saldoApos: number;
};

export type MovimentoRequest = {
  tipo: TipoMovimento;
  quantidade: number;
  motivo: string;
};

const CHAVE = ["produtos"];

export function useProdutos() {
  return useQuery({
    queryKey: CHAVE,
    queryFn: () => chamarApi<Produto[]>("/api/v1/produtos"),
  });
}

//Cria (sem id) ou atualiza (com id). Depois de salvar, a lista recarrega sozinha.
export function useSalvarProduto() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, dados }: { id?: string; dados: ProdutoRequest }) =>
      id
        ? chamarApi<Produto>(`/api/v1/produtos/${id}`, "PUT", dados)
        : chamarApi<Produto>("/api/v1/produtos", "POST", dados),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}

//Produto não é apagado: é desativado, porque pedidos antigos apontam para ele
export function useAlterarSituacaoProduto() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, ativo }: { id: string; ativo: boolean }) =>
      chamarApi<Produto>(`/api/v1/produtos/${ativo ? "ativar" : "desativar"}/${id}`, "PATCH"),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}

export function useMovimentos(produtoId: string) {
  return useQuery({
    queryKey: [...CHAVE, produtoId, "movimentos"],
    queryFn: () => chamarApi<Movimento[]>(`/api/v1/produtos/${produtoId}/movimentos`),
  });
}

//Depois do lançamento, recarrega o histórico e o saldo na lista de produtos
export function useLancarMovimento(produtoId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (dados: MovimentoRequest) =>
      chamarApi<Movimento>(`/api/v1/produtos/${produtoId}/movimentos`, "POST", dados),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVE }),
  });
}
