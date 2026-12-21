"use client";

import { useQuery } from "@tanstack/react-query";
import { chamarApi } from "@/lib/api";

export type EmpresaNaPlataforma = {
  id: string;
  nome: string;
  segmento: string;
  dataCadastro: string;
  plano: "Gratis" | "Pro";
  status: string | null;
  validaAte: string | null;
  pessoas: number;
  modulosLigados: number;
};

export function useEmpresasDaPlataforma() {
  return useQuery({
    queryKey: ["admin", "empresas"],
    queryFn: () => chamarApi<EmpresaNaPlataforma[]>("/api/v1/admin/empresas"),
  });
}
