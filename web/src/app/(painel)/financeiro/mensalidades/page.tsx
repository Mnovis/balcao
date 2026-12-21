"use client";

import Link from "next/link";
import { useState } from "react";
import { toast } from "sonner";
import { ExigeModulo } from "@/components/ExigeModulo";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useClientes } from "@/hooks/useClientes";
import { type Mensalidade, useAlterarSituacaoMensalidade, useMensalidades, useSalvarMensalidade } from "@/hooks/useFinanceiro";
import { useSessao } from "@/hooks/useSessao";
import { mensagensDoErro } from "@/lib/api";
import { formatarMoeda } from "@/lib/formatar";
import { podeEditarFinanceiro } from "@/lib/permissoes";

export default function MensalidadesPage() {
  return (
    <ExigeModulo modulos={["Financeiro"]}>
      <Mensalidades />
    </ExigeModulo>
  );
}

function Mensalidades() {
  const mensalidades = useMensalidades();
  //O Atendente só consulta: os botões de cadastrar, editar e desativar nem aparecem
  const podeEditar = podeEditarFinanceiro(useSessao().data?.perfil);
  const alterarSituacao = useAlterarSituacaoMensalidade();
  //null: janela fechada; "nova": cadastro; Mensalidade: edição dessa mensalidade
  const [editando, setEditando] = useState<Mensalidade | "nova" | null>(null);

  function alternarSituacao(mensalidade: Mensalidade) {
    alterarSituacao.mutate(
      { id: mensalidade.id, ativa: !mensalidade.ativa },
      {
        onSuccess: () => toast.success(mensalidade.ativa ? "Mensalidade desativada." : "Mensalidade reativada."),
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  return (
    <div className="mx-auto max-w-4xl space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-xl font-semibold">Mensalidades</h1>
          <p className="text-sm text-muted-foreground">
            Cobranças que se repetem todo mês. O lançamento de cada mês aparece sozinho no caixa.{" "}
            <Link href="/financeiro" className="underline">
              Voltar para o financeiro
            </Link>
          </p>
        </div>
        {podeEditar && <Button onClick={() => setEditando("nova")}>Nova mensalidade</Button>}
      </div>

      {mensalidades.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {mensalidades.isError && <ListaDeErros erros={mensagensDoErro(mensalidades.error)} />}

      {mensalidades.data && mensalidades.data.length === 0 && (
        <p className="rounded-lg border border-dashed p-8 text-center text-muted-foreground">
          Nenhuma mensalidade cadastrada ainda.{podeEditar && <> Clique em &quot;Nova mensalidade&quot; para começar.</>}
        </p>
      )}

      {mensalidades.data && mensalidades.data.length > 0 && (
        <div className="rounded-lg border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Cliente</TableHead>
                <TableHead>Descrição</TableHead>
                <TableHead className="text-right">Valor</TableHead>
                <TableHead>Vence</TableHead>
                <TableHead>Situação</TableHead>
                {podeEditar && <TableHead className="text-right">Ações</TableHead>}
              </TableRow>
            </TableHeader>
            <TableBody>
              {mensalidades.data.map((mensalidade) => (
                <TableRow key={mensalidade.id} className={mensalidade.ativa ? undefined : "text-muted-foreground"}>
                  <TableCell className="font-medium">{mensalidade.clienteNome}</TableCell>
                  <TableCell>{mensalidade.descricao}</TableCell>
                  <TableCell className="text-right tabular-nums">{formatarMoeda(mensalidade.valor)}</TableCell>
                  <TableCell>todo dia {mensalidade.diaVencimento}</TableCell>
                  <TableCell>
                    <Badge variant={mensalidade.ativa ? "secondary" : "outline"}>{mensalidade.ativa ? "Ativa" : "Desativada"}</Badge>
                  </TableCell>
                  {podeEditar && (
                    <TableCell className="space-x-2 text-right whitespace-nowrap">
                      <Button variant="outline" size="sm" onClick={() => setEditando(mensalidade)}>
                        Editar
                      </Button>
                      <Button variant="ghost" size="sm" onClick={() => alternarSituacao(mensalidade)} disabled={alterarSituacao.isPending}>
                        {mensalidade.ativa ? "Desativar" : "Reativar"}
                      </Button>
                    </TableCell>
                  )}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}

      <Dialog open={editando !== null} onOpenChange={(aberta) => !aberta && setEditando(null)}>
        <DialogContent className="sm:max-w-md">
          {editando !== null && (
            <FormularioMensalidade
              //key nova a cada abertura: o formulário começa limpo ou com os dados da mensalidade
              key={editando === "nova" ? "nova" : editando.id}
              mensalidade={editando === "nova" ? null : editando}
              aoSalvar={() => setEditando(null)}
            />
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}

function FormularioMensalidade({ mensalidade, aoSalvar }: { mensalidade: Mensalidade | null; aoSalvar: () => void }) {
  const salvar = useSalvarMensalidade();
  const clientes = useClientes();

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    const dados = {
      clienteId: String(form.get("clienteId")),
      descricao: String(form.get("descricao")),
      valor: Number(form.get("valor")),
      diaVencimento: Number(form.get("diaVencimento")),
    };

    salvar.mutate(
      { id: mensalidade?.id, dados },
      {
        onSuccess: () => {
          toast.success(mensalidade ? "Mensalidade atualizada. Vale a partir do próximo mês." : "Mensalidade cadastrada. O primeiro mês já está no caixa.");
          aoSalvar();
        },
      },
    );
  }

  return (
    <form onSubmit={enviar} className="space-y-4">
      <DialogHeader>
        <DialogTitle>{mensalidade ? "Editar mensalidade" : "Nova mensalidade"}</DialogTitle>
      </DialogHeader>

      <div className="space-y-2">
        <Label htmlFor="clienteId">Cliente</Label>
        <NativeSelect id="clienteId" name="clienteId" defaultValue={mensalidade?.clienteId ?? ""} className="w-full" required>
          <NativeSelectOption value="" disabled>
            Escolha o cliente
          </NativeSelectOption>
          {clientes.data?.map((cliente) => (
            <NativeSelectOption key={cliente.id} value={cliente.id}>
              {cliente.nome}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </div>
      <div className="space-y-2">
        <Label htmlFor="descricao">Descrição</Label>
        <Input id="descricao" name="descricao" maxLength={100} placeholder="Plano mensal, aluguel do apto 101" defaultValue={mensalidade?.descricao} required />
      </div>
      <div className="grid grid-cols-2 gap-3">
        <div className="space-y-2">
          <Label htmlFor="valor">Valor (R$)</Label>
          <Input id="valor" name="valor" type="number" step="0.01" min="0.01" defaultValue={mensalidade?.valor} required />
        </div>
        <div className="space-y-2">
          <Label htmlFor="diaVencimento">Dia do vencimento</Label>
          <Input id="diaVencimento" name="diaVencimento" type="number" min="1" max="28" defaultValue={mensalidade?.diaVencimento ?? 10} required />
        </div>
      </div>
      <p className="text-xs text-muted-foreground">De 1 a 28, para o dia existir em todo mês. Quem atrasar recebe um aviso por e-mail no dia seguinte.</p>

      {salvar.isError && <ListaDeErros erros={mensagensDoErro(salvar.error)} />}

      <DialogFooter>
        <Button type="submit" disabled={salvar.isPending}>
          {salvar.isPending ? "Salvando..." : "Salvar"}
        </Button>
      </DialogFooter>
    </form>
  );
}
