"use client";

import { useQuery } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

//Cada bloco vem nulo quando o módulo dele está desligado
export type Painel = {
  de: string;
  ate: string;
  anteriorDe: string;
  anteriorAte: string;
  calculadoEm: string;
  faturamento: { total: number; totalAnterior: number; porDia: { dia: string; valor: number }[] } | null;
  pedidos: {
    entregues: number;
    entreguesAnterior: number;
    porStatus: { status: string; quantidade: number }[];
    maisVendidos: { nome: string; quantidade: number; valor: number }[];
  } | null;
  agenda: {
    horasMarcadas: number;
    horasAbertas: number;
    ocupacao: number;
    ocupacaoAnterior: number;
    porRecurso: { nome: string; horasMarcadas: number; ocupacao: number }[];
  } | null;
  clientes: { novos: number; novosAnterior: number; porDia: { dia: string; quantidade: number }[] };
};

export function usePainel(de: string, ate: string) {
  return useQuery({
    queryKey: ["painel", de, ate],
    queryFn: () => chamarApi<Painel>(`/api/v1/relatorios/painel?de=${de}&ate=${ate}`),
    enabled: de !== "" && ate !== "" && de <= ate,
    staleTime: 60_000, //a API guarda o painel por 60 segundos: pedir antes disso traz o mesmo
  });
}
