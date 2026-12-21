"use client";

import Link from "next/link";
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
import { Button, buttonVariants } from "@/components/ui/button";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select";
import { Textarea } from "@/components/ui/textarea";
import {
  type Agendamento,
  NOMES_STATUS_AGENDAMENTO,
  useAgendamentos,
  useAlterarStatusAgendamento,
  useRecursos,
  useSalvarAgendamento,
} from "@/hooks/useAgenda";
import { useClientes } from "@/hooks/useClientes";
import { mensagensDoErro } from "@/lib/api";
import {
  brasiliaParaUtc,
  diaEmBrasilia,
  diasDaSemana,
  distribuirEmColunas,
  formatarDiaCurto,
  formatarHora,
  inicioDaSemana,
  minutosNoDia,
  somarDias,
  utcParaBrasilia,
} from "@/lib/datas";
import { cn } from "@/lib/utils";

//A grade mostra das 6h às 22h. Horário fora disso não aparece nela.
const HORA_INICIAL = 6;
const HORA_FINAL = 22;
const PX_POR_HORA = 48;
const HORAS = Array.from({ length: HORA_FINAL - HORA_INICIAL }, (_, i) => HORA_INICIAL + i);
const DURACOES = [30, 45, 60, 90, 120, 180];

type Janela =
  | { tipo: "marcar"; inicio: string; recursoId: string } //inicio no formato do datetime-local, em Brasília
  | { tipo: "remarcar"; horario: Agendamento }
  | { tipo: "detalhe"; horario: Agendamento };

export default function AgendaPage() {
  return (
    <ExigeModulo modulos={["Agenda"]}>
      <Agenda />
    </ExigeModulo>
  );
}

function Agenda() {
  const [segunda, setSegunda] = useState(() => inicioDaSemana(new Date()));
  const [recursoId, setRecursoId] = useState("");
  const [janela, setJanela] = useState<Janela | null>(null);
  const [cancelando, setCancelando] = useState<Agendamento | null>(null);

  const recursos = useRecursos();
  const domingo = somarDias(segunda, 7);
  const agendamentos = useAgendamentos(segunda.toISOString(), domingo.toISOString(), recursoId);
  //Cancelado libera o horário: some da grade
  const visiveis = (agendamentos.data ?? []).filter((a) => a.status !== "Cancelado");
  const dias = diasDaSemana(segunda);
  const hoje = formatarDiaCurto(diaEmBrasilia(new Date()));
  //O "agora" da tela é lido uma vez, ao abrir: decide quais horas já passaram na grade
  const [agora] = useState(() => Date.now());

  function marcarEm(dia: Date, hora: number) {
    setJanela({ tipo: "marcar", inicio: `${utcParaBrasilia(dia).slice(0, 10)}T${String(hora).padStart(2, "0")}:00`, recursoId });
  }

  function marcarNaProximaHora() {
    const proxima = new Date(Math.ceil(agora / 3_600_000) * 3_600_000);
    setJanela({ tipo: "marcar", inicio: utcParaBrasilia(proxima), recursoId });
  }

  const ativos = recursos.data?.filter((r) => r.ativo) ?? [];

  return (
    <div className="mx-auto max-w-7xl space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold">Agenda</h1>
          <p className="text-sm text-muted-foreground">
            {formatarDiaCurto(dias[0])} a {formatarDiaCurto(dias[6])}, horário de Brasília
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Button variant="outline" size="sm" onClick={() => setSegunda(somarDias(segunda, -7))}>
            ‹ Anterior
          </Button>
          <Button variant="outline" size="sm" onClick={() => setSegunda(inicioDaSemana(new Date()))}>
            Hoje
          </Button>
          <Button variant="outline" size="sm" onClick={() => setSegunda(somarDias(segunda, 7))}>
            Próxima ›
          </Button>
          <NativeSelect aria-label="Recurso" value={recursoId} onChange={(e) => setRecursoId(e.target.value)}>
            <NativeSelectOption value="">Todos os recursos</NativeSelectOption>
            {recursos.data?.map((r) => (
              <NativeSelectOption key={r.id} value={r.id}>
                {r.nome}
              </NativeSelectOption>
            ))}
          </NativeSelect>
          <Link href="/agenda/recursos" className={cn(buttonVariants({ variant: "outline", size: "sm" }))}>
            Recursos
          </Link>
          <Button size="sm" onClick={marcarNaProximaHora} disabled={ativos.length === 0}>
            Marcar horário
          </Button>
        </div>
      </div>

      {recursos.data && ativos.length === 0 && (
        <p className="rounded-lg border border-dashed p-6 text-center text-muted-foreground">
          Cadastre um recurso (profissional, sala ou imóvel) em{" "}
          <Link href="/agenda/recursos" className="underline">
            Recursos
          </Link>{" "}
          para começar a marcar horários.
        </p>
      )}
      {agendamentos.isError && <ListaDeErros erros={mensagensDoErro(agendamentos.error)} />}

      {/* Em tela pequena, a semana rola para o lado */}
      <div className="overflow-x-auto rounded-lg border">
        <div className="grid min-w-[56rem] grid-cols-[3.5rem_repeat(7,minmax(0,1fr))]">
          <div className="border-b" />
          {dias.map((dia) => (
            <div
              key={dia.toISOString()}
              className={cn("border-b border-l px-2 py-2 text-center text-sm font-medium", formatarDiaCurto(dia) === hoje && "bg-muted")}
            >
              {formatarDiaCurto(dia)}
            </div>
          ))}

          <div>
            {HORAS.map((hora) => (
              <div key={hora} className="pr-2 text-right text-xs text-muted-foreground" style={{ height: PX_POR_HORA }}>
                {String(hora).padStart(2, "0")}:00
              </div>
            ))}
          </div>

          {dias.map((dia) => {
            const doDia = visiveis.filter((a) => {
              const inicio = minutosNoDia(a.inicio, dia);
              return inicio < 24 * 60 && minutosNoDia(a.fim, dia) > 0;
            });

            return (
              <div key={dia.toISOString()} className="relative border-l" style={{ height: HORAS.length * PX_POR_HORA }}>
                {HORAS.map((hora) => {
                  const jaPassou = dia.getTime() + (hora + 1) * 3_600_000 <= agora;
                  return (
                    <button
                      key={hora}
                      type="button"
                      aria-label={`Marcar ${formatarDiaCurto(dia)} às ${hora}h`}
                      disabled={jaPassou || ativos.length === 0}
                      onClick={() => marcarEm(dia, hora)}
                      className="block w-full border-t border-dashed hover:bg-muted/60 disabled:cursor-default disabled:bg-muted/30 disabled:hover:bg-muted/30"
                      style={{ height: PX_POR_HORA }}
                    />
                  );
                })}

                {distribuirEmColunas(doDia).map(({ item, coluna, colunas }) => {
                  //Corta o que passa das bordas da grade (das 6h às 22h)
                  const topo = Math.max(minutosNoDia(item.inicio, dia) - HORA_INICIAL * 60, 0);
                  const fundo = Math.min(minutosNoDia(item.fim, dia) - HORA_INICIAL * 60, HORAS.length * 60);
                  if (fundo <= 0 || topo >= HORAS.length * 60) return null;

                  return (
                    <button
                      key={item.id}
                      type="button"
                      onClick={() => setJanela({ tipo: "detalhe", horario: item })}
                      className={cn(
                        "absolute overflow-hidden rounded-md border px-1.5 py-1 text-left text-xs shadow-sm",
                        item.status === "Concluido" ? "border-border bg-muted text-muted-foreground" : "border-primary/30 bg-primary/10",
                      )}
                      style={{
                        top: (topo * PX_POR_HORA) / 60,
                        height: Math.max(((fundo - topo) * PX_POR_HORA) / 60 - 2, 18),
                        left: `calc(${(coluna / colunas) * 100}% + 2px)`,
                        width: `calc(${100 / colunas}% - 4px)`,
                      }}
                    >
                      <span className="block truncate font-medium">
                        {formatarHora(item.inicio)} {item.clienteNome}
                      </span>
                      <span className="block truncate text-muted-foreground">{item.recursoNome}</span>
                    </button>
                  );
                })}
              </div>
            );
          })}
        </div>
      </div>

      <Dialog open={janela !== null} onOpenChange={(aberta) => !aberta && setJanela(null)}>
        <DialogContent className="sm:max-w-md">
          {janela?.tipo === "detalhe" && (
            <DetalheDoHorario
              horario={janela.horario}
              aoRemarcar={() => setJanela({ tipo: "remarcar", horario: janela.horario })}
              aoCancelar={() => {
                setCancelando(janela.horario);
                setJanela(null);
              }}
              aoFechar={() => setJanela(null)}
            />
          )}
          {(janela?.tipo === "marcar" || janela?.tipo === "remarcar") && (
            <FormularioHorario
              key={janela.tipo === "remarcar" ? janela.horario.id : janela.inicio}
              horario={janela.tipo === "remarcar" ? janela.horario : null}
              inicioSugerido={janela.tipo === "marcar" ? janela.inicio : utcParaBrasilia(janela.horario.inicio)}
              recursoSugerido={janela.tipo === "marcar" ? janela.recursoId : janela.horario.recursoId}
              aoSalvar={() => setJanela(null)}
            />
          )}
        </DialogContent>
      </Dialog>

      <ConfirmarCancelamento horario={cancelando} aoFechar={() => setCancelando(null)} />
    </div>
  );
}

function DetalheDoHorario({
  horario,
  aoRemarcar,
  aoCancelar,
  aoFechar,
}: {
  horario: Agendamento;
  aoRemarcar: () => void;
  aoCancelar: () => void;
  aoFechar: () => void;
}) {
  const alterar = useAlterarStatusAgendamento();
  const marcado = horario.status === "Marcado";
  const [comecou] = useState(() => Date.parse(horario.inicio) <= Date.now());

  function concluir() {
    alterar.mutate(
      { id: horario.id, acao: "concluir" },
      {
        onSuccess: () => {
          toast.success("Horário concluído.");
          aoFechar();
        },
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  return (
    <div className="space-y-4">
      <DialogHeader>
        <DialogTitle>{horario.clienteNome}</DialogTitle>
      </DialogHeader>
      <dl className="grid grid-cols-[6rem_1fr] gap-y-2 text-sm">
        <dt className="text-muted-foreground">Recurso</dt>
        <dd>{horario.recursoNome}</dd>
        <dt className="text-muted-foreground">Horário</dt>
        <dd>
          {formatarDiaCurto(diaEmBrasilia(horario.inicio))}, das{" "}
          {formatarHora(horario.inicio)} às {formatarHora(horario.fim)}
        </dd>
        <dt className="text-muted-foreground">Situação</dt>
        <dd>
          <Badge variant={marcado ? "secondary" : "outline"}>{NOMES_STATUS_AGENDAMENTO[horario.status]}</Badge>
        </dd>
        {horario.observacoes && (
          <>
            <dt className="text-muted-foreground">Observações</dt>
            <dd className="whitespace-pre-wrap">{horario.observacoes}</dd>
          </>
        )}
      </dl>

      {marcado && (
        <DialogFooter className="gap-2">
          <Button variant="ghost" onClick={aoCancelar}>
            Cancelar horário
          </Button>
          <Button variant="outline" onClick={aoRemarcar}>
            Remarcar
          </Button>
          {/* Só dá para concluir o que já começou */}
          <Button onClick={concluir} disabled={!comecou || alterar.isPending} title={comecou ? undefined : "Disponível quando o horário começar"}>
            Concluir
          </Button>
        </DialogFooter>
      )}
    </div>
  );
}

function FormularioHorario({
  horario,
  inicioSugerido,
  recursoSugerido,
  aoSalvar,
}: {
  horario: Agendamento | null;
  inicioSugerido: string;
  recursoSugerido: string;
  aoSalvar: () => void;
}) {
  const salvar = useSalvarAgendamento();
  const clientes = useClientes();
  const recursos = useRecursos();
  const duracaoAtual = horario ? (Date.parse(horario.fim) - Date.parse(horario.inicio)) / 60000 : 60;
  //Remarcação com uma duração fora da lista: ela entra na lista para não mudar sem querer
  const duracoes = DURACOES.includes(duracaoAtual) ? DURACOES : [...DURACOES, duracaoAtual].sort((a, b) => a - b);

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    const inicio = brasiliaParaUtc(String(form.get("inicio")));
    const fim = new Date(Date.parse(inicio) + Number(form.get("duracao")) * 60000).toISOString();

    salvar.mutate(
      {
        id: horario?.id,
        dados: {
          clienteId: String(form.get("clienteId")),
          recursoId: String(form.get("recursoId")),
          inicio,
          fim,
          observacoes: String(form.get("observacoes")),
        },
      },
      {
        onSuccess: () => {
          toast.success(horario ? "Horário remarcado." : "Horário marcado.");
          aoSalvar();
        },
      },
    );
  }

  return (
    <form onSubmit={enviar} className="space-y-4">
      <DialogHeader>
        <DialogTitle>{horario ? "Remarcar horário" : "Marcar horário"}</DialogTitle>
      </DialogHeader>

      <div className="space-y-2">
        <Label htmlFor="clienteId">Cliente</Label>
        <NativeSelect id="clienteId" name="clienteId" defaultValue={horario?.clienteId ?? ""} required className="w-full [&_select]:w-full">
          <NativeSelectOption value="" disabled>
            Escolha o cliente
          </NativeSelectOption>
          {clientes.data?.map((c) => (
            <NativeSelectOption key={c.id} value={c.id}>
              {c.nome}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </div>
      <div className="space-y-2">
        <Label htmlFor="recursoId">Recurso</Label>
        <NativeSelect id="recursoId" name="recursoId" defaultValue={recursoSugerido} required className="w-full [&_select]:w-full">
          <NativeSelectOption value="" disabled>
            Escolha o recurso
          </NativeSelectOption>
          {recursos.data
            ?.filter((r) => r.ativo)
            .map((r) => (
              <NativeSelectOption key={r.id} value={r.id}>
                {r.nome}
              </NativeSelectOption>
            ))}
        </NativeSelect>
      </div>
      <div className="grid grid-cols-[1fr_8rem] gap-3">
        <div className="space-y-2">
          <Label htmlFor="inicio">Início (Brasília)</Label>
          <Input id="inicio" name="inicio" type="datetime-local" step={900} defaultValue={inicioSugerido} required />
        </div>
        <div className="space-y-2">
          <Label htmlFor="duracao">Duração</Label>
          <NativeSelect id="duracao" name="duracao" defaultValue={String(duracaoAtual)} className="w-full [&_select]:w-full">
            {duracoes.map((minutos) => (
              <NativeSelectOption key={minutos} value={minutos}>
                {minutos < 60 ? `${minutos} min` : `${minutos / 60} h`.replace(".", ",")}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </div>
      </div>
      <div className="space-y-2">
        <Label htmlFor="observacoes">Observações (opcional)</Label>
        <Textarea id="observacoes" name="observacoes" maxLength={500} rows={2} defaultValue={horario?.observacoes ?? ""} />
      </div>

      {salvar.isError && <ListaDeErros erros={mensagensDoErro(salvar.error)} />}

      <DialogFooter>
        <Button type="submit" disabled={salvar.isPending}>
          {salvar.isPending ? "Salvando..." : horario ? "Remarcar" : "Marcar"}
        </Button>
      </DialogFooter>
    </form>
  );
}

function ConfirmarCancelamento({ horario, aoFechar }: { horario: Agendamento | null; aoFechar: () => void }) {
  const alterar = useAlterarStatusAgendamento();

  function confirmar() {
    if (!horario) return;
    alterar.mutate(
      { id: horario.id, acao: "cancelar" },
      {
        onSuccess: () => {
          toast.success("Horário cancelado.");
          aoFechar();
        },
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  return (
    <AlertDialog open={horario !== null} onOpenChange={(aberta) => !aberta && aoFechar()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Cancelar este horário?</AlertDialogTitle>
          <AlertDialogDescription>
            {horario?.clienteNome}, {horario && formatarHora(horario.inicio)} com {horario?.recursoNome}. O horário fica livre para outra marcação, e
            o cancelamento não pode ser desfeito.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Voltar</AlertDialogCancel>
          <AlertDialogAction variant="destructive" onClick={confirmar} disabled={alterar.isPending}>
            {alterar.isPending ? "Cancelando..." : "Cancelar horário"}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
