"use client";

import { MutationCache, QueryCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { ErroDaApi } from "@/lib/api";

//O QueryClient guarda as respostas da API em memória (cache) e recarrega quando preciso.
//Se qualquer chamada voltar 401 (login vencido), a pessoa volta para /entrar.
export function Providers({ children }: { children: React.ReactNode }) {
  const router = useRouter();

  const [queryClient] = useState(() => {
    const aoFalhar = (erro: Error) => {
      if (erro instanceof ErroDaApi && erro.status === 401) {
        router.replace("/entrar");
        router.refresh();
      }
    };

    return new QueryClient({
      queryCache: new QueryCache({ onError: aoFalhar }),
      mutationCache: new MutationCache({ onError: aoFalhar }),
      defaultOptions: { queries: { retry: false } },
    });
  });

  return <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>;
}
