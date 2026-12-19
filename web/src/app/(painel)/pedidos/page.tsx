"use client";

import { useState } from "react";
import { toast } from "sonner";
import { ExigeModulo } from "@/components/ExigeModulo";
import { ListaDeErros } from "@/components/ListaDeErros";
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Textarea } from "@/components/ui/textarea";
import { useClientes } from "@/hooks/useClientes";
import { type AcaoPedido, type Pedido, useAlterarPedido, useCriarPedido, usePedidos } from "@/hooks/usePedidos";
import { useProdutos } from "@/hooks/useProdutos";
import { mensagensDoErro } from "@/lib/api";
import { formatarDataHora, formatarMoeda, formatarQuantidade } from "@/lib/formatar";
import {
  NOMES_STATUS,
  podeCancelar,
  podeConverter,
  proximoStatus,
  type StatusPedido,
  type TipoPedido,
  totalDoPedido,
} from "@/lib/pedido";

export default function PedidosPage() {
  return (
    <ExigeModulo modulos={["Pedidos"]}>
      <Pedidos />
    </ExigeModulo>
  );
}

function Pedidos() {
  const [filtros, setFiltros] = useState({ tipo: "", status: "" });
  const pedidos = usePedidos(filtros);
  const alterar = useAlterarPedido();
  const [novo, setNovo] = useState(false);
  const [cancelando, setCancelando] = useState<Pedido | null>(null);

  function executar(pedido: Pedido, acao: AcaoPedido, sucesso: string) {
    alterar.mutate(
      { id: pedido.id, acao },
      {
        onSuccess: () => {
          toast.success(sucesso);
          setCancelando(null);
        },
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  return (
    <div className="mx-auto max-w-6xl space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-xl font-semibold">Pedidos e orçamentos</h1>
        <div className="flex items-center gap-2">
          <NativeSelect
            aria-label="Filtrar por tipo"
            value={filtros.tipo}
            onChange={(e) => setFiltros({ ...filtros, tipo: e.target.value })}
          >
            <NativeSelectOption value="">Todos os tipos</NativeSelectOption>
            <NativeSelectOption value="Pedido">Pedidos</NativeSelectOption>
            <NativeSelectOption value="Orcamento">Orçamentos</NativeSelectOption>
          </NativeSelect>
          <NativeSelect
            aria-label="Filtrar por status"
            value={filtros.status}
            onChange={(e) => setFiltros({ ...filtros, status: e.target.value })}
          >
            <NativeSelectOption value="">Todos os status</NativeSelectOption>
            {Object.entries(NOMES_STATUS).map(([valor, nome]) => (
              <NativeSelectOption key={valor} value={valor}>
                {nome}
              </NativeSelectOption>
            ))}
          </NativeSelect>
          <Button onClick={() => setNovo(true)}>Novo</Button>
        </div>
      </div>

      {pedidos.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {pedidos.isError && <ListaDeErros erros={mensagensDoErro(pedidos.error)} />}

      {pedidos.data && pedidos.data.length === 0 && (
        <p className="rounded-lg border border-dashed p-8 text-center text-muted-foreground">
          Nenhum pedido ou orçamento por aqui. Clique em &quot;Novo&quot; para registrar.
        </p>
      )}

      {pedidos.data && pedidos.data.length > 0 && (
        <div className="rounded-lg border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Quando</TableHead>
                <TableHead>Cliente</TableHead>
                <TableHead>Itens</TableHead>
                <TableHead className="text-right">Total</TableHead>
                <TableHead>Status</TableHead>
                <TableHead className="text-right">Ações</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {pedidos.data.map((pedido) => {
                const proximo = proximoStatus(pedido.status);
                return (
                  <TableRow key={pedido.id}>
                    <TableCell className="whitespace-nowrap">{formatarDataHora(pedido.dataCadastro)}</TableCell>
                    <TableCell>{pedido.clienteNome ?? <span className="text-muted-foreground">Balcão</span>}</TableCell>
                    <TableCell className="max-w-64 truncate" title={resumoDosItens(pedido)}>
                      {resumoDosItens(pedido)}
                    </TableCell>
                    <TableCell className="text-right tabular-nums">{formatarMoeda(pedido.total)}</TableCell>
                    <TableCell className="space-x-1 whitespace-nowrap">
                      {pedido.tipo === "Orcamento" && <Badge variant="outline">Orçamento</Badge>}
                      <Badge variant={corDoStatus(pedido.status)}>{NOMES_STATUS[pedido.status]}</Badge>
                    </TableCell>
                    <TableCell className="space-x-2 text-right whitespace-nowrap">
                      {podeConverter(pedido.tipo, pedido.status) && (
                        <Button size="sm" disabled={alterar.isPending} onClick={() => executar(pedido, "converter", "Orçamento virou pedido.")}>
                          Virar pedido
                        </Button>
                      )}
                      {proximo && (
                        <Button
                          size="sm"
                          variant="outline"
                          disabled={alterar.isPending}
                          onClick={() => executar(pedido, "avancar", `Pedido ${NOMES_STATUS[proximo].toLowerCase()}.`)}
                        >
                          {NOMES_STATUS[proximo]}
                        </Button>
                      )}
                      {podeCancelar(pedido.status) && (
                        <Button size="sm" variant="ghost" onClick={() => setCancelando(pedido)}>
                          Cancelar
                        </Button>
                      )}
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </div>
      )}

      <Dialog open={novo} onOpenChange={setNovo}>
        <DialogContent className="sm:max-w-2xl">{novo && <NovoPedido aoSalvar={() => setNovo(false)} />}</DialogContent>
      </Dialog>

      <AlertDialog open={cancelando !== null} onOpenChange={(aberta) => !aberta && setCancelando(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Cancelar {cancelando?.tipo === "Orcamento" ? "orçamento" : "pedido"}?</AlertDialogTitle>
            <AlertDialogDescription>
              {cancelando?.tipo === "Orcamento"
                ? "O orçamento será cancelado e não poderá mais virar pedido."
                : "Os itens voltam para o estoque. Essa ação não pode ser desfeita."}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Voltar</AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              disabled={alterar.isPending}
              onClick={() => cancelando && executar(cancelando, "cancelar", "Cancelado.")}
            >
              Cancelar
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}

function resumoDosItens(pedido: Pedido): string {
  return pedido.itens.map((i) => `${formatarQuantidade(i.quantidade)}× ${i.produtoNome}`).join(", ");
}

function corDoStatus(status: StatusPedido): "default" | "secondary" | "outline" | "destructive" {
  if (status === "Cancelado") return "destructive";
  if (status === "Entregue") return "outline";
  if (status === "Aberto") return "secondary";
  return "default";
}

type LinhaItem = { chave: number; produtoId: string; quantidade: string };

function NovoPedido({ aoSalvar }: { aoSalvar: () => void }) {
  const criar = useCriarPedido();
  const produtos = useProdutos();
  const clientes = useClientes();
  const [tipo, setTipo] = useState<TipoPedido>("Pedido");
  const [linhas, setLinhas] = useState<LinhaItem[]>([{ chave: 0, produtoId: "", quantidade: "1" }]);

  const ativos = produtos.data?.filter((p) => p.ativo) ?? [];
  const precoDe = (id: string) => ativos.find((p) => p.id === id)?.preco ?? 0;
  const itensPreenchidos = linhas
    .filter((l) => l.produtoId !== "" && Number(l.quantidade) > 0)
    .map((l) => ({ produtoId: l.produtoId, quantidade: Number(l.quantidade) }));
  //Prévia do total na tela; o valor oficial é o que a API calcular
  const total = totalDoPedido(itensPreenchidos.map((i) => ({ quantidade: i.quantidade, precoUnitario: precoDe(i.produtoId) })));

  function alterarLinha(chave: number, mudanca: Partial<LinhaItem>) {
    setLinhas(linhas.map((l) => (l.chave === chave ? { ...l, ...mudanca } : l)));
  }

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    const clienteId = String(form.get("clienteId"));

    criar.mutate(
      { tipo, clienteId: clienteId === "" ? null : clienteId, observacoes: String(form.get("observacoes")), itens: itensPreenchidos },
      {
        onSuccess: () => {
          toast.success(tipo === "Pedido" ? "Pedido registrado." : "Orçamento registrado.");
          aoSalvar();
        },
      },
    );
  }

  return (
    <form onSubmit={enviar} className="space-y-4">
      <DialogHeader>
        <DialogTitle>{tipo === "Pedido" ? "Novo pedido" : "Novo orçamento"}</DialogTitle>
      </DialogHeader>

      <div className="grid grid-cols-2 gap-3">
        <div className="space-y-2">
          <Label htmlFor="tipo">Tipo</Label>
          <NativeSelect id="tipo" className="w-full" value={tipo} onChange={(e) => setTipo(e.target.value as TipoPedido)}>
            <NativeSelectOption value="Pedido">Pedido (baixa o estoque agora)</NativeSelectOption>
            <NativeSelectOption value="Orcamento">Orçamento (baixa quando virar pedido)</NativeSelectOption>
          </NativeSelect>
        </div>
        <div className="space-y-2">
          <Label htmlFor="clienteId">Cliente {tipo === "Pedido" && "(opcional)"}</Label>
          <NativeSelect id="clienteId" name="clienteId" className="w-full" defaultValue="">
            <NativeSelectOption value="">{tipo === "Pedido" ? "Balcão (sem cadastro)" : "Escolha o cliente"}</NativeSelectOption>
            {clientes.data?.map((c) => (
              <NativeSelectOption key={c.id} value={c.id}>
                {c.nome}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </div>
      </div>

      <div className="space-y-2">
        <Label>Itens</Label>
        {linhas.map((linha) => (
          <div key={linha.chave} className="grid grid-cols-[1fr_7rem_6rem_auto] items-center gap-2">
            <NativeSelect
              aria-label="Produto"
              className="w-full"
              value={linha.produtoId}
              onChange={(e) => alterarLinha(linha.chave, { produtoId: e.target.value })}
            >
              <NativeSelectOption value="">Escolha o produto</NativeSelectOption>
              {ativos.map((p) => (
                <NativeSelectOption key={p.id} value={p.id}>
                  {p.nome} · {formatarMoeda(p.preco)}/{p.unidade}
                </NativeSelectOption>
              ))}
            </NativeSelect>
            <Input
              aria-label="Quantidade"
              type="number"
              min="0.001"
              step="0.001"
              value={linha.quantidade}
              onChange={(e) => alterarLinha(linha.chave, { quantidade: e.target.value })}
            />
            <span className="text-right text-sm tabular-nums">
              {linha.produtoId ? formatarMoeda(totalDoPedido([{ quantidade: Number(linha.quantidade) || 0, precoUnitario: precoDe(linha.produtoId) }])) : "—"}
            </span>
            <Button
              type="button"
              variant="ghost"
              size="sm"
              aria-label="Remover item"
              disabled={linhas.length === 1}
              onClick={() => setLinhas(linhas.filter((l) => l.chave !== linha.chave))}
            >
              ✕
            </Button>
          </div>
        ))}
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => setLinhas([...linhas, { chave: Math.max(...linhas.map((l) => l.chave)) + 1, produtoId: "", quantidade: "1" }])}
        >
          Adicionar item
        </Button>
      </div>

      <div className="space-y-2">
        <Label htmlFor="observacoes">Observações</Label>
        <Textarea id="observacoes" name="observacoes" maxLength={500} placeholder="Sem cebola, entregar pela manhã..." />
      </div>

      {produtos.data && ativos.length === 0 && (
        <p className="text-sm text-muted-foreground">Cadastre produtos antes de registrar um pedido.</p>
      )}
      {criar.isError && <ListaDeErros erros={mensagensDoErro(criar.error)} />}

      <DialogFooter className="items-center sm:justify-between">
        <span className="text-lg font-semibold tabular-nums">Total: {formatarMoeda(total)}</span>
        <Button type="submit" disabled={criar.isPending}>
          {criar.isPending ? "Salvando..." : "Salvar"}
        </Button>
      </DialogFooter>
    </form>
  );
}
