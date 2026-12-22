"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Button } from "@/components/ui/button";
import { mensagensDeErro, postJson } from "@/lib/api";
import { EMPRESAS_DE_DEMO } from "@/lib/demo";

type Situacao = { ativa: boolean; renovaTodoDia: boolean };

//Um botão por empresa de exemplo: entra como o Dono, sem digitar email nem senha
export function EntrarComoDemo() {
  const router = useRouter();
  const [situacao, setSituacao] = useState<Situacao | null>(null);
  const [entrando, setEntrando] = useState<string | null>(null);
  const [erros, setErros] = useState<string[]>([]);

  useEffect(() => {
    fetch("/api/sessao/demo")
      .then((resposta) => resposta.json() as Promise<Situacao>)
      .then(setSituacao)
      .catch(() => setSituacao(null));
  }, []);

  if (!situacao?.ativa) return null;

  async function entrar(email: string) {
    setEntrando(email);
    try {
      const resposta = await postJson("/api/sessao/demo", { email });
      if (!resposta.ok) {
        setErros(await mensagensDeErro(resposta));
        return;
      }
      router.replace("/"); //a tela inicial escolhe pelo papel
      router.refresh();
    } finally {
      setEntrando(null);
    }
  }

  return (
    <section aria-labelledby="titulo-demo" className="w-full max-w-sm space-y-3">
      <div>
        <h2 id="titulo-demo" className="font-medium">
          Entrar como demo
        </h2>
        <p className="text-sm text-muted-foreground">
          Escolha uma empresa de exemplo e entre como o Dono.
          {situacao.renovaTodoDia && " Os dados da demonstração voltam ao início todo dia."}
        </p>
      </div>
      <div className="grid grid-cols-2 gap-2">
        {EMPRESAS_DE_DEMO.map((demo) => (
          <Button
            key={demo.email}
            variant="outline"
            className="h-auto flex-col items-start py-2"
            disabled={entrando !== null}
            onClick={() => entrar(demo.email)}
          >
            <span>{entrando === demo.email ? "Entrando..." : demo.empresa}</span>
            <span className="text-xs font-normal text-muted-foreground">{demo.segmento}</span>
          </Button>
        ))}
      </div>
      <ListaDeErros erros={erros} />
    </section>
  );
}
