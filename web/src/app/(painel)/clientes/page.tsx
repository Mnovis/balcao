"use client";

import { useState } from "react";
import { toast } from "sonner";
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
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Textarea } from "@/components/ui/textarea";
import { type Cliente, useClientes, useExcluirCliente, useSalvarCliente } from "@/hooks/useClientes";
import { ErroDaApi } from "@/lib/api";
import { formatarData } from "@/lib/formatar";

export default function ClientesPage() {
  const clientes = useClientes();
  //null: janela fechada; "novo": cadastro; Cliente: edição desse cliente
  const [editando, setEditando] = useState<Cliente | "novo" | null>(null);
  const [excluindo, setExcluindo] = useState<Cliente | null>(null);

  return (
    <div className="mx-auto max-w-5xl space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-semibold">Clientes</h1>
        <Button onClick={() => setEditando("novo")}>Novo cliente</Button>
      </div>

      {clientes.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {clientes.isError && <ListaDeErros erros={mensagens(clientes.error)} />}

      {clientes.data && clientes.data.length === 0 && (
        <p className="rounded-lg border border-dashed p-8 text-center text-muted-foreground">
          Nenhum cliente cadastrado ainda. Clique em &quot;Novo cliente&quot; para começar.
        </p>
      )}

      {clientes.data && clientes.data.length > 0 && (
        <div className="rounded-lg border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Nome</TableHead>
                <TableHead>Telefone</TableHead>
                <TableHead>Email</TableHead>
                <TableHead>Cadastro</TableHead>
                <TableHead className="text-right">Ações</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {clientes.data.map((cliente) => (
                <TableRow key={cliente.id}>
                  <TableCell className="font-medium">{cliente.nome}</TableCell>
                  <TableCell>{cliente.telefone ?? "—"}</TableCell>
                  <TableCell>{cliente.email ?? "—"}</TableCell>
                  <TableCell>{formatarData(cliente.dataCadastro)}</TableCell>
                  <TableCell className="space-x-2 text-right">
                    <Button variant="outline" size="sm" onClick={() => setEditando(cliente)}>
                      Editar
                    </Button>
                    <Button variant="destructive" size="sm" onClick={() => setExcluindo(cliente)}>
                      Excluir
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}

      <Dialog open={editando !== null} onOpenChange={(aberta) => !aberta && setEditando(null)}>
        <DialogContent className="sm:max-w-md">
          {editando !== null && (
            <FormularioCliente
              //key nova a cada abertura: o formulário começa limpo ou com os dados do cliente
              key={editando === "novo" ? "novo" : editando.id}
              cliente={editando === "novo" ? null : editando}
              aoSalvar={() => setEditando(null)}
            />
          )}
        </DialogContent>
      </Dialog>

      <ConfirmarExclusao cliente={excluindo} aoFechar={() => setExcluindo(null)} />
    </div>
  );
}

function FormularioCliente({ cliente, aoSalvar }: { cliente: Cliente | null; aoSalvar: () => void }) {
  const salvar = useSalvarCliente();

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    const dados = {
      nome: String(form.get("nome")),
      telefone: String(form.get("telefone")),
      email: String(form.get("email")),
      observacoes: String(form.get("observacoes")),
    };

    salvar.mutate(
      { id: cliente?.id, dados },
      {
        onSuccess: () => {
          toast.success(cliente ? "Cliente atualizado." : "Cliente cadastrado.");
          aoSalvar();
        },
      },
    );
  }

  return (
    <form onSubmit={enviar} className="space-y-4">
      <DialogHeader>
        <DialogTitle>{cliente ? "Editar cliente" : "Novo cliente"}</DialogTitle>
      </DialogHeader>

      <div className="space-y-2">
        <Label htmlFor="nome">Nome</Label>
        <Input id="nome" name="nome" defaultValue={cliente?.nome} required autoFocus />
      </div>
      <div className="space-y-2">
        <Label htmlFor="telefone">Telefone</Label>
        <Input id="telefone" name="telefone" type="tel" placeholder="(21) 99999-9999" defaultValue={cliente?.telefone ?? ""} />
      </div>
      <div className="space-y-2">
        <Label htmlFor="email">Email</Label>
        <Input id="email" name="email" type="email" defaultValue={cliente?.email ?? ""} />
      </div>
      <div className="space-y-2">
        <Label htmlFor="observacoes">Observações</Label>
        <Textarea id="observacoes" name="observacoes" maxLength={1000} defaultValue={cliente?.observacoes ?? ""} />
      </div>

      {salvar.isError && <ListaDeErros erros={mensagens(salvar.error)} />}

      <DialogFooter>
        <Button type="submit" disabled={salvar.isPending}>
          {salvar.isPending ? "Salvando..." : "Salvar"}
        </Button>
      </DialogFooter>
    </form>
  );
}

function ConfirmarExclusao({ cliente, aoFechar }: { cliente: Cliente | null; aoFechar: () => void }) {
  const excluir = useExcluirCliente();

  function confirmar() {
    if (!cliente) return;
    excluir.mutate(cliente.id, {
      onSuccess: () => {
        toast.success("Cliente excluído.");
        aoFechar();
      },
      onError: (erro) => toast.error(mensagens(erro).join(" ")),
    });
  }

  return (
    <AlertDialog open={cliente !== null} onOpenChange={(aberta) => !aberta && aoFechar()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Excluir cliente?</AlertDialogTitle>
          <AlertDialogDescription>
            {cliente?.nome} será excluído. Essa ação não pode ser desfeita.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Cancelar</AlertDialogCancel>
          <AlertDialogAction variant="destructive" onClick={confirmar} disabled={excluir.isPending}>
            {excluir.isPending ? "Excluindo..." : "Excluir"}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}

function mensagens(erro: Error): string[] {
  return erro instanceof ErroDaApi ? erro.mensagens : ["Não foi possível falar com o servidor. Tente novamente."];
}
