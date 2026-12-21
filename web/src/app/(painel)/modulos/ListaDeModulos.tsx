"use client";

import Link from "next/link";
import { toast } from "sonner";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Badge } from "@/components/ui/badge";
import { Switch } from "@/components/ui/switch";
import { useAssinatura } from "@/hooks/useAssinatura";
import { type NomeModulo, nomeNaTela, useAlterarModulo, useModulos } from "@/hooks/useModulos";
import { mensagensDoErro } from "@/lib/api";
import { usoDosModulos } from "@/lib/plano";

const DESCRICOES: Record<NomeModulo, string> = {
  Pedidos: "Cadastro de produtos, pedidos com itens e status, e orçamentos que viram pedido com um clique.",
  Estoque: "Saldo dos produtos, entradas e saídas, baixa automática nas vendas e aviso de estoque baixo.",
  Agenda: "Horários por profissional, sala ou imóvel, sem dois no mesmo lugar, e lembrete por e-mail 24 horas antes.",
  Financeiro: "Caixa do mês com receitas e despesas, venda entregue que vira receita sozinha, mensalidades e aviso de vencidas.",
  Relatorios: "Painel com faturamento, pedidos, ocupação da agenda e clientes novos, exportação para CSV e resumo semanal por e-mail.",
};

export function ListaDeModulos({ podeAlterar }: { podeAlterar: boolean }) {
  const modulos = useModulos();
  const alterar = useAlterarModulo();
  const assinatura = useAssinatura({ enabled: podeAlterar }); //o plano é só do Dono
  const uso = modulos.data && assinatura.data ? usoDosModulos(modulos.data, assinatura.data.limiteDeModulos) : null;

  function alternar(modulo: NomeModulo, ativo: boolean) {
    alterar.mutate(
      { modulo, ativo },
      {
        onSuccess: () => toast.success(`${nomeNaTela(modulo)} ${ativo ? "ligado" : "desligado"}.`),
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  if (modulos.isPending) return <p className="text-muted-foreground">Carregando...</p>;
  if (modulos.isError) return <ListaDeErros erros={mensagensDoErro(modulos.error)} />;

  return (
    <div className="space-y-3">
      {!podeAlterar && (
        <p className="rounded-md bg-muted px-3 py-2 text-sm">Só o Dono da empresa liga e desliga módulos.</p>
      )}
      {uso && (
        <p className="rounded-md bg-muted px-3 py-2 text-sm">
          <strong>{uso}</strong> módulos do plano Grátis em uso.{" "}
          <Link href="/plano" className="underline underline-offset-4">
            Assine o Pro
          </Link>{" "}
          para ligar todos.
        </p>
      )}
      {modulos.data.map(({ modulo, ativo, bloqueadoPeloPlano }) => (
        <label key={modulo} className="flex items-center justify-between gap-4 rounded-lg border p-4">
          <span>
            <span className="flex items-center gap-2 font-medium">
              {nomeNaTela(modulo)}
              {bloqueadoPeloPlano && <Badge variant="outline">Bloqueado pelo plano</Badge>}
            </span>
            <span className="block text-sm text-muted-foreground">{DESCRICOES[modulo]}</span>
          </span>
          <Switch
            checked={ativo}
            onCheckedChange={(ligado) => alternar(modulo, ligado)}
            disabled={!podeAlterar || alterar.isPending}
            aria-label={`${ativo ? "Desligar" : "Ligar"} ${nomeNaTela(modulo)}`}
          />
        </label>
      ))}
    </div>
  );
}
