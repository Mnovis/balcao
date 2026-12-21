"use client";

import { useMutation, useQuery } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

export type Assinatura = {
  plano: "Gratis" | "Pro";
  status: "Ativa" | "Atrasada" | "Incompleta" | "Cancelada" | null;
  validaAte: string | null;
  limiteDeModulos: number | null;
  temAssinaturaNoStripe: boolean;
};

export const CHAVE_ASSINATURA = ["assinatura"];

//refetchInterval: a tela do plano passa uma função para conferir de novo enquanto espera o pagamento
export function useAssinatura(opcoes?: { enabled?: boolean; refetchInterval?: (plano?: string) => number | false }) {
  return useQuery<Assinatura>({
    queryKey: CHAVE_ASSINATURA,
    queryFn: () => chamarApi<Assinatura>("/api/v1/assinatura"),
    enabled: opcoes?.enabled,
    refetchInterval: opcoes?.refetchInterval && ((query) => opcoes.refetchInterval!(query.state.data?.plano)),
  });
}

//A API devolve a URL da página do Stripe; o navegador vai para lá
function useIrParaOStripe(caminho: string) {
  return useMutation({
    mutationFn: () => chamarApi<{ url: string }>(caminho, "POST"),
    onSuccess: ({ url }) => window.location.assign(url),
  });
}

export const useAbrirCheckout = () => useIrParaOStripe("/api/v1/assinatura/checkout");
export const useAbrirPortal = () => useIrParaOStripe("/api/v1/assinatura/portal");
