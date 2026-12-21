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
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { type Membro, useCancelarConvite, useConvidar, useEquipe, useRemoverMembro } from "@/hooks/useEquipe";
import { useSessao } from "@/hooks/useSessao";
import { mensagensDoErro } from "@/lib/api";
import { formatarData, formatarDataHora } from "@/lib/formatar";
import { podeRemover } from "@/lib/permissoes";

export default function EquipePage() {
  const equipe = useEquipe();
  const perfil = useSessao().data?.perfil;
  const cancelar = useCancelarConvite();
  const [removendo, setRemovendo] = useState<Membro | null>(null);

  function cancelarConvite(id: string, email: string) {
    cancelar.mutate(id, {
      onSuccess: () => toast.success(`Convite de ${email} cancelado.`),
      onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
    });
  }

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <div>
        <h1 className="text-xl font-semibold">Equipe</h1>
        <p className="text-sm text-muted-foreground">
          Convide quem trabalha com você. Cada pessoa entra com o próprio login e vê só o que o papel permite.
        </p>
      </div>

      <FormularioConvite />

      {equipe.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {equipe.isError && <ListaDeErros erros={mensagensDoErro(equipe.error)} />}

      {equipe.data && (
        <>
          <section className="space-y-2">
            <h2 className="font-medium">Pessoas</h2>
            <div className="rounded-lg border">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Nome</TableHead>
                    <TableHead>Email</TableHead>
                    <TableHead>Papel</TableHead>
                    <TableHead>Desde</TableHead>
                    <TableHead className="text-right">Ações</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {equipe.data.membros.map((membro) => (
                    <TableRow key={membro.usuarioId}>
                      <TableCell className="font-medium">{membro.nome}</TableCell>
                      <TableCell>{membro.email}</TableCell>
                      <TableCell>
                        <Badge variant={membro.perfil === "Dono" ? "default" : "secondary"}>{membro.perfil}</Badge>
                      </TableCell>
                      <TableCell>{formatarData(membro.desde)}</TableCell>
                      <TableCell className="text-right">
                        {podeRemover(perfil, membro.perfil) && (
                          <Button variant="destructive" size="sm" onClick={() => setRemovendo(membro)}>
                            Remover
                          </Button>
                        )}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          </section>

          <section className="space-y-2">
            <h2 className="font-medium">Convites pendentes</h2>
            {equipe.data.convites.length === 0 ? (
              <p className="rounded-lg border border-dashed p-6 text-center text-sm text-muted-foreground">
                Nenhum convite esperando resposta.
              </p>
            ) : (
              <div className="rounded-lg border">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>Email</TableHead>
                      <TableHead>Papel</TableHead>
                      <TableHead>Vale até</TableHead>
                      <TableHead className="text-right">Ações</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {equipe.data.convites.map((convite) => (
                      <TableRow key={convite.id}>
                        <TableCell>{convite.email}</TableCell>
                        <TableCell>{convite.perfil}</TableCell>
                        <TableCell>{formatarDataHora(convite.expiraEm)}</TableCell>
                        <TableCell className="text-right">
                          <Button
                            variant="outline"
                            size="sm"
                            disabled={cancelar.isPending}
                            onClick={() => cancelarConvite(convite.id, convite.email)}
                          >
                            Cancelar
                          </Button>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </div>
            )}
          </section>
        </>
      )}

      <ConfirmarRemocao membro={removendo} aoFechar={() => setRemovendo(null)} />
    </div>
  );
}

function FormularioConvite() {
  const convidar = useConvidar();

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const formulario = evento.currentTarget;
    const form = new FormData(formulario);
    const email = String(form.get("email"));

    convidar.mutate(
      { email, perfil: String(form.get("perfil")) },
      {
        onSuccess: () => {
          toast.success(`Convite enviado para ${email}.`);
          formulario.reset();
        },
      },
    );
  }

  return (
    <form onSubmit={enviar} className="space-y-3 rounded-lg border p-4">
      <h2 className="font-medium">Convidar pessoa</h2>
      <div className="grid grid-cols-[1fr_10rem_auto] items-end gap-2">
        <div className="space-y-2">
          <Label htmlFor="email">Email</Label>
          <Input id="email" name="email" type="email" required placeholder="pessoa@exemplo.com" />
        </div>
        <div className="space-y-2">
          <Label htmlFor="perfil">Papel</Label>
          <NativeSelect id="perfil" name="perfil" defaultValue="Atendente" className="w-full">
            <NativeSelectOption value="Atendente">Atendente</NativeSelectOption>
            <NativeSelectOption value="Gerente">Gerente</NativeSelectOption>
          </NativeSelect>
        </div>
        <Button type="submit" disabled={convidar.isPending}>
          {convidar.isPending ? "Enviando..." : "Convidar"}
        </Button>
      </div>
      <p className="text-xs text-muted-foreground">
        Atendente: pedidos, clientes e consulta de produtos. Gerente: também estoque e equipe. O link vale 7 dias.
      </p>
      {convidar.isError && <ListaDeErros erros={mensagensDoErro(convidar.error)} />}
    </form>
  );
}

function ConfirmarRemocao({ membro, aoFechar }: { membro: Membro | null; aoFechar: () => void }) {
  const remover = useRemoverMembro();

  function confirmar() {
    if (!membro) return;

    remover.mutate(membro.usuarioId, {
      onSuccess: () => {
        toast.success(`${membro.nome} saiu da equipe.`);
        aoFechar();
      },
      onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
    });
  }

  return (
    <AlertDialog open={membro !== null} onOpenChange={(aberta) => !aberta && aoFechar()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Remover da equipe?</AlertDialogTitle>
          <AlertDialogDescription>
            {membro?.nome} perde o acesso a esta empresa na hora. A conta no Balcão continua existindo, e dá para convidar de novo.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Cancelar</AlertDialogCancel>
          <AlertDialogAction variant="destructive" onClick={confirmar} disabled={remover.isPending}>
            {remover.isPending ? "Removendo..." : "Remover"}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
