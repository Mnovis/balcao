"use client";

import { useSearchParams } from "next/navigation";
import { Suspense, useState } from "react";
import { toast } from "sonner";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { useAbrirCheckout, useAbrirPortal, useAssinatura } from "@/hooks/useAssinatura";
import { mensagensDoErro } from "@/lib/api";
import { formatarData } from "@/lib/formatar";
import { continuarConferindo, INTERVALO_DA_CONFERENCIA_MS } from "@/lib/plano";

export default function PlanoPage() {
  return (
    <div className="mx-auto max-w-2xl space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Plano</h1>
        <p className="text-sm text-muted-foreground">
          O Grátis deixa ligar 2 módulos. O Pro libera todos por R$ 49,00 por mês.
        </p>
      </div>
      {/* useSearchParams precisa de Suspense para a página não travar na pré-renderização */}
      <Suspense fallback={<p className="text-muted-foreground">Carregando...</p>}>
        <SituacaoDoPlano />
      </Suspense>
    </div>
  );
}

function SituacaoDoPlano() {
  //Volta do Stripe com ?pagamento=ok: a API pode levar uns segundos para receber o aviso do pagamento
  const voltouDoPagamento = useSearchParams().get("pagamento") === "ok";
  const [inicio] = useState(() => Date.now());

  const assinatura = useAssinatura({
    refetchInterval: (plano) =>
      voltouDoPagamento && continuarConferindo(plano, inicio, Date.now()) ? INTERVALO_DA_CONFERENCIA_MS : false,
  });
  const checkout = useAbrirCheckout();
  const portal = useAbrirPortal();

  const mostrarErro = (erro: Error) => toast.error(mensagensDoErro(erro).join(" "));

  if (assinatura.isPending) return <p className="text-muted-foreground">Carregando...</p>;
  if (assinatura.isError) return <ListaDeErros erros={mensagensDoErro(assinatura.error)} />;

  const { plano, status, validaAte, temAssinaturaNoStripe } = assinatura.data;
  const pro = plano === "Pro";
  const conferindo = voltouDoPagamento && !pro && continuarConferindo(plano, inicio, assinatura.dataUpdatedAt); //hora da última consulta: a tela não muda sozinha entre consultas

  return (
    <Card>
      <CardHeader>
        <CardTitle className="flex items-center gap-2">
          {pro ? "Pro" : "Grátis"}
          {status === "Atrasada" && <Badge variant="destructive">Pagamento atrasado</Badge>}
        </CardTitle>
        <CardDescription>
          {pro
            ? validaAte
              ? `Todos os módulos liberados. Período pago até ${formatarData(validaAte)}.`
              : "Todos os módulos liberados, sem data de fim."
            : "Até 2 módulos ligados. Os dados dos outros ficam guardados."}
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-3">
        {conferindo && (
          <p role="status" className="rounded-md bg-muted px-3 py-2 text-sm">
            Confirmando o pagamento com o Stripe...
          </p>
        )}
        {voltouDoPagamento && !pro && !conferindo && (
          <p role="status" className="rounded-md bg-muted px-3 py-2 text-sm">
            O pagamento ainda não foi confirmado. Atualize a página em alguns minutos.
          </p>
        )}
        {voltouDoPagamento && pro && (
          <p role="status" className="rounded-md bg-muted px-3 py-2 text-sm">
            Pagamento confirmado. Bem-vindo ao Pro!
          </p>
        )}

        <div className="flex flex-wrap gap-2">
          {!pro && (
            <Button onClick={() => checkout.mutate(undefined, { onError: mostrarErro })} disabled={checkout.isPending}>
              {checkout.isPending ? "Abrindo o pagamento..." : "Assinar o Pro"}
            </Button>
          )}
          {temAssinaturaNoStripe && (
            <Button
              variant="outline"
              onClick={() => portal.mutate(undefined, { onError: mostrarErro })}
              disabled={portal.isPending}
            >
              Gerenciar assinatura
            </Button>
          )}
        </div>
        {temAssinaturaNoStripe && (
          <p className="text-sm text-muted-foreground">
            Em Gerenciar assinatura você troca o cartão ou cancela. Ao cancelar, o Pro vale até o fim do período pago.
          </p>
        )}
      </CardContent>
    </Card>
  );
}
