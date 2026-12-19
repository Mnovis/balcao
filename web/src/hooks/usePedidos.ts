"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";
import type { StatusPedido, TipoPedido } from "@/lib/pedido";

export type ItemPedido = {
  produtoId: string;
  produtoNome: string;
  unidade: string;
  quantidade: number;
  precoUnitario: number;
  total: number;
};

export type Pedido = {
  id: string;
  tipo: TipoPedido;
  status: StatusPedido;
  clienteId: string | null;
  clienteNome: string | null;
  observacoes: string | null;
  total: number;
  dataCadastro: string;
  dataAtualizacao: string;
  itens: ItemPedido[];
};

//Sem preço: a API usa o preço do cadastro do produto no dia
export type PedidoRequest = {
  tipo: TipoPedido;
  clienteId: string | null;
  observacoes: string;
  itens: { produtoId: string; quantidade: number }[];
};

export type AcaoPedido = "avancar" | "cancelar" | "converter";

const CHAVE = ["pedidos"];

export function usePedidos(filtros: { tipo: string; status: string }) {
  const busca = new URLSearchParams(Object.entries(filtros).filter(([, valor]) => valor !== ""));

  return useQuery({
    queryKey: [...CHAVE, filtros],
    queryFn: () => chamarApi<Pedido[]>(`/api/v1/pedidos?${busca}`),
  });
}

//Pedido e venda mexem no estoque: depois, recarrega pedidos e produtos (saldo)
function useRecarregar() {
  const queryClient = useQueryClient();

  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: CHAVE }),
      queryClient.invalidateQueries({ queryKey: ["produtos"] }),
    ]);
}

export function useCriarPedido() {
  const recarregar = useRecarregar();

  return useMutation({
    mutationFn: (dados: PedidoRequest) => chamarApi<Pedido>("/api/v1/pedidos", "POST", dados),
    onSuccess: recarregar,
  });
}

export function useAlterarPedido() {
  const recarregar = useRecarregar();

  return useMutation({
    mutationFn: ({ id, acao }: { id: string; acao: AcaoPedido }) =>
      chamarApi<Pedido>(`/api/v1/pedidos/${acao}/${id}`, "PATCH"),
    onSuccess: recarregar,
  });
}
