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
import {
  NOMES_TIPO_RECURSO,
  type Recurso,
  type TipoRecurso,
  useAlterarSituacaoRecurso,
  useRecursos,
  useSalvarRecurso,
} from "@/hooks/useAgenda";
import { useSessao } from "@/hooks/useSessao";
import { mensagensDoErro } from "@/lib/api";
import { podeEditarRecursos } from "@/lib/permissoes";

export default function RecursosPage() {
  return (
    <ExigeModulo modulos={["Agenda"]}>
      <Recursos />
    </ExigeModulo>
  );
}

function Recursos() {
  const recursos = useRecursos();
  //O Atendente só consulta: os botões de cadastrar, editar e desativar nem aparecem
  const podeEditar = podeEditarRecursos(useSessao().data?.perfil);
  const alterarSituacao = useAlterarSituacaoRecurso();
  //null: janela fechada; "novo": cadastro; Recurso: edição desse recurso
  const [editando, setEditando] = useState<Recurso | "novo" | null>(null);

  function alternarSituacao(recurso: Recurso) {
    alterarSituacao.mutate(
      { id: recurso.id, ativo: !recurso.ativo },
      {
        onSuccess: () => toast.success(recurso.ativo ? "Recurso desativado." : "Recurso reativado."),
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  return (
    <div className="mx-auto max-w-4xl space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-xl font-semibold">Recursos da agenda</h1>
          <p className="text-sm text-muted-foreground">
            Quem ou o que a agenda reserva: profissional, sala ou imóvel.{" "}
            <Link href="/agenda" className="underline">
              Voltar para a agenda
            </Link>
          </p>
        </div>
        {podeEditar && <Button onClick={() => setEditando("novo")}>Novo recurso</Button>}
      </div>

      {recursos.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {recursos.isError && <ListaDeErros erros={mensagensDoErro(recursos.error)} />}

      {recursos.data && recursos.data.length === 0 && (
        <p className="rounded-lg border border-dashed p-8 text-center text-muted-foreground">
          Nenhum recurso cadastrado ainda.{podeEditar && <> Clique em &quot;Novo recurso&quot; para começar.</>}
        </p>
      )}

      {recursos.data && recursos.data.length > 0 && (
        <div className="rounded-lg border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Recurso</TableHead>
                <TableHead>Tipo</TableHead>
                <TableHead>Situação</TableHead>
                {podeEditar && <TableHead className="text-right">Ações</TableHead>}
              </TableRow>
            </TableHeader>
            <TableBody>
              {recursos.data.map((recurso) => (
                <TableRow key={recurso.id} className={recurso.ativo ? undefined : "text-muted-foreground"}>
                  <TableCell className="font-medium">{recurso.nome}</TableCell>
                  <TableCell>{NOMES_TIPO_RECURSO[recurso.tipo]}</TableCell>
                  <TableCell>
                    <Badge variant={recurso.ativo ? "secondary" : "outline"}>{recurso.ativo ? "Ativo" : "Desativado"}</Badge>
                  </TableCell>
                  {podeEditar && (
                    <TableCell className="space-x-2 text-right whitespace-nowrap">
                      <Button variant="outline" size="sm" onClick={() => setEditando(recurso)}>
                        Editar
                      </Button>
                      <Button variant="ghost" size="sm" onClick={() => alternarSituacao(recurso)} disabled={alterarSituacao.isPending}>
                        {recurso.ativo ? "Desativar" : "Reativar"}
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
            <FormularioRecurso
              //key nova a cada abertura: o formulário começa limpo ou com os dados do recurso
              key={editando === "novo" ? "novo" : editando.id}
              recurso={editando === "novo" ? null : editando}
              aoSalvar={() => setEditando(null)}
            />
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}

function FormularioRecurso({ recurso, aoSalvar }: { recurso: Recurso | null; aoSalvar: () => void }) {
  const salvar = useSalvarRecurso();

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    const dados = { nome: String(form.get("nome")), tipo: String(form.get("tipo")) as TipoRecurso };

    salvar.mutate(
      { id: recurso?.id, dados },
      {
        onSuccess: () => {
          toast.success(recurso ? "Recurso atualizado." : "Recurso cadastrado.");
          aoSalvar();
        },
      },
    );
  }

  return (
    <form onSubmit={enviar} className="space-y-4">
      <DialogHeader>
        <DialogTitle>{recurso ? "Editar recurso" : "Novo recurso"}</DialogTitle>
      </DialogHeader>

      <div className="space-y-2">
        <Label htmlFor="nome">Nome</Label>
        <Input id="nome" name="nome" maxLength={100} placeholder="Prof. Marcos, Sala 2, Apto 101" defaultValue={recurso?.nome} required autoFocus />
      </div>
      <div className="space-y-2">
        <Label htmlFor="tipo">Tipo</Label>
        <NativeSelect id="tipo" name="tipo" defaultValue={recurso?.tipo ?? "Profissional"} className="w-full">
          {Object.entries(NOMES_TIPO_RECURSO).map(([valor, nome]) => (
            <NativeSelectOption key={valor} value={valor}>
              {nome}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </div>

      {salvar.isError && <ListaDeErros erros={mensagensDoErro(salvar.error)} />}

      <DialogFooter>
        <Button type="submit" disabled={salvar.isPending}>
          {salvar.isPending ? "Salvando..." : "Salvar"}
        </Button>
      </DialogFooter>
    </form>
  );
}
