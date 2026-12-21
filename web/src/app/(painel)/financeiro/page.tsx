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
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useClientes } from "@/hooks/useClientes";
import {
  type Lancamento,
  type TipoLancamento,
  useAlterarLancamento,
  useLancamentos,
  useResumoDoMes,
  useSalvarLancamento,
} from "@/hooks/useFinanceiro";
import { useSessao } from "@/hooks/useSessao";
import { mensagensDoErro } from "@/lib/api";
import { formatarDiaDoCalendario, hojeEmBrasilia, nomeDoMes, somarMeses } from "@/lib/datas";
import { formatarMoeda } from "@/lib/formatar";
import { podeEditarFinanceiro } from "@/lib/permissoes";
import { cn } from "@/lib/utils";

const CATEGORIAS = ["Venda", "Mensalidade", "Serviço", "Comissão", "Aluguel", "Fornecedor", "Salários", "Contas", "Impostos", "Outros"];

export default function FinanceiroPage() {
  return (
    <ExigeModulo modulos={["Financeiro"]}>
      <Financeiro />
    </ExigeModulo>
  );
}

function Financeiro() {
  //Hoje é lido uma vez, ao abrir a página: o mês inicial e o vencimento sugerido saem dele
  const [hoje] = useState(() => hojeEmBrasilia(new Date()));
  const [mes, setMes] = useState(() => hoje.slice(0, 7));
  const [tipo, setTipo] = useState("");
  const [situacao, setSituacao] = useState("");

  const resumo = useResumoDoMes(mes);
  const lancamentos = useLancamentos(mes, tipo, situacao);
  //O Atendente só consulta: os botões de lançar, editar, excluir e dar baixa nem aparecem
  const podeEditar = podeEditarFinanceiro(useSessao().data?.perfil);
  const alterar = useAlterarLancamento();

  //null: janela fechada; "novo": cadastro; Lancamento: edição desse lançamento
  const [editando, setEditando] = useState<Lancamento | "novo" | null>(null);
  const [excluindo, setExcluindo] = useState<Lancamento | null>(null);

  function darBaixa(lancamento: Lancamento) {
    alterar.mutate(
      { id: lancamento.id, acao: "pagar" },
      {
        onSuccess: () => toast.success(lancamento.tipo === "Receita" ? "Recebimento registrado." : "Pagamento registrado."),
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  function excluir() {
    if (!excluindo) return;
    alterar.mutate(
      { id: excluindo.id, acao: "excluir" },
      {
        onSuccess: () => {
          toast.success("Lançamento excluído.");
          setExcluindo(null);
        },
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  return (
    <div className="mx-auto max-w-6xl space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold">Financeiro</h1>
          <p className="text-sm text-muted-foreground">
            O caixa do mês pelo vencimento. Pedido entregue entra sozinho como receita.{" "}
            <Link href="/financeiro/mensalidades" className="underline">
              Mensalidades
            </Link>
          </p>
        </div>
        <div className="flex items-center gap-2">
          <Button variant="outline" size="sm" onClick={() => setMes(somarMeses(mes, -1))} aria-label="Mês anterior">
            ‹
          </Button>
          <span className="inline-block w-40 text-center font-medium first-letter:uppercase">{nomeDoMes(mes)}</span>
          <Button variant="outline" size="sm" onClick={() => setMes(somarMeses(mes, 1))} aria-label="Próximo mês">
            ›
          </Button>
          {mes !== hoje.slice(0, 7) && (
            <Button variant="ghost" size="sm" onClick={() => setMes(hoje.slice(0, 7))}>
              Este mês
            </Button>
          )}
          {podeEditar && <Button onClick={() => setEditando("novo")}>Novo lançamento</Button>}
        </div>
      </div>

      {resumo.isError && <ListaDeErros erros={mensagensDoErro(resumo.error)} />}
      {resumo.data && (
        <div className="grid grid-cols-2 gap-3 md:grid-cols-5">
          <Cartao titulo="Recebido" valor={resumo.data.recebido} cor="text-emerald-700" />
          <Cartao titulo="A receber" valor={resumo.data.aReceber} vencido={resumo.data.aReceberVencido} />
          <Cartao titulo="Pago" valor={resumo.data.pago} cor="text-rose-700" />
          <Cartao titulo="A pagar" valor={resumo.data.aPagar} vencido={resumo.data.aPagarVencido} />
          <Cartao
            titulo="Saldo do mês"
            subtitulo="recebido menos pago"
            valor={resumo.data.saldo}
            cor={resumo.data.saldo < 0 ? "text-rose-700" : "text-emerald-700"}
          />
        </div>
      )}

      <div className="flex flex-wrap gap-2">
        <NativeSelect aria-label="Tipo" value={tipo} onChange={(e) => setTipo(e.target.value)}>
          <NativeSelectOption value="">Receitas e despesas</NativeSelectOption>
          <NativeSelectOption value="Receita">Só receitas</NativeSelectOption>
          <NativeSelectOption value="Despesa">Só despesas</NativeSelectOption>
        </NativeSelect>
        <NativeSelect aria-label="Situação" value={situacao} onChange={(e) => setSituacao(e.target.value)}>
          <NativeSelectOption value="">Todas as situações</NativeSelectOption>
          <NativeSelectOption value="Aberto">Em aberto</NativeSelectOption>
          <NativeSelectOption value="Vencido">Vencidos</NativeSelectOption>
          <NativeSelectOption value="Pago">Pagos</NativeSelectOption>
        </NativeSelect>
      </div>

      {lancamentos.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {lancamentos.isError && <ListaDeErros erros={mensagensDoErro(lancamentos.error)} />}

      {lancamentos.data && lancamentos.data.length === 0 && (
        <p className="rounded-lg border border-dashed p-8 text-center text-muted-foreground">
          Nenhum lançamento {tipo || situacao ? "com esses filtros" : "neste mês"}.
        </p>
      )}

      {lancamentos.data && lancamentos.data.length > 0 && (
        <div className="rounded-lg border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Vencimento</TableHead>
                <TableHead>Descrição</TableHead>
                <TableHead className="text-right">Valor</TableHead>
                <TableHead>Situação</TableHead>
                {podeEditar && <TableHead className="text-right">Ações</TableHead>}
              </TableRow>
            </TableHeader>
            <TableBody>
              {lancamentos.data.map((lancamento) => {
                //Pago não muda; a receita de um pedido só muda pelo pedido
                const editavel = lancamento.situacao !== "Pago" && !lancamento.pedidoId;

                return (
                  <TableRow key={lancamento.id} className={lancamento.situacao === "Vencido" ? "bg-destructive/5" : undefined}>
                    <TableCell className="whitespace-nowrap">{formatarDiaDoCalendario(lancamento.vencimento)}</TableCell>
                    <TableCell>
                      <div className="font-medium">{lancamento.descricao}</div>
                      <div className="text-xs text-muted-foreground">
                        {lancamento.categoria}
                        {lancamento.clienteNome && ` · ${lancamento.clienteNome}`}
                      </div>
                    </TableCell>
                    <TableCell
                      className={cn(
                        "text-right whitespace-nowrap tabular-nums",
                        lancamento.tipo === "Receita" ? "text-emerald-700" : "text-rose-700",
                      )}
                    >
                      {lancamento.tipo === "Receita" ? "+ " : "− "}
                      {formatarMoeda(lancamento.valor)}
                    </TableCell>
                    <TableCell>
                      <Situacao lancamento={lancamento} />
                    </TableCell>
                    {podeEditar && (
                      <TableCell className="space-x-2 text-right whitespace-nowrap">
                        {lancamento.situacao !== "Pago" && (
                          <Button size="sm" onClick={() => darBaixa(lancamento)} disabled={alterar.isPending}>
                            {lancamento.tipo === "Receita" ? "Recebido" : "Pago"}
                          </Button>
                        )}
                        {editavel && (
                          <>
                            <Button variant="outline" size="sm" onClick={() => setEditando(lancamento)}>
                              Editar
                            </Button>
                            <Button variant="ghost" size="sm" onClick={() => setExcluindo(lancamento)}>
                              Excluir
                            </Button>
                          </>
                        )}
                      </TableCell>
                    )}
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </div>
      )}

      <Dialog open={editando !== null} onOpenChange={(aberta) => !aberta && setEditando(null)}>
        <DialogContent className="sm:max-w-md">
          {editando !== null && (
            <FormularioLancamento
              //key nova a cada abertura: o formulário começa limpo ou com os dados do lançamento
              key={editando === "novo" ? "novo" : editando.id}
              lancamento={editando === "novo" ? null : editando}
              //Sugestão de vencimento: hoje, se o mês aberto é o atual; senão, o dia 1 do mês aberto
              vencimentoSugerido={mes === hoje.slice(0, 7) ? hoje : `${mes}-01`}
              aoSalvar={() => setEditando(null)}
            />
          )}
        </DialogContent>
      </Dialog>

      <AlertDialog open={excluindo !== null} onOpenChange={(aberta) => !aberta && setExcluindo(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Excluir este lançamento?</AlertDialogTitle>
            <AlertDialogDescription>
              {excluindo?.descricao}, {excluindo && formatarMoeda(excluindo.valor)}, com vencimento em{" "}
              {excluindo && formatarDiaDoCalendario(excluindo.vencimento)}. A exclusão não pode ser desfeita.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Voltar</AlertDialogCancel>
            <AlertDialogAction variant="destructive" onClick={excluir} disabled={alterar.isPending}>
              {alterar.isPending ? "Excluindo..." : "Excluir"}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}

function Cartao({
  titulo,
  subtitulo,
  valor,
  vencido,
  cor,
}: {
  titulo: string;
  subtitulo?: string;
  valor: number;
  vencido?: number;
  cor?: string;
}) {
  return (
    <div className="rounded-lg border p-4">
      <p className="text-sm text-muted-foreground">{titulo}</p>
      <p className={cn("text-lg font-semibold tabular-nums", valor !== 0 && cor)}>{formatarMoeda(valor)}</p>
      {subtitulo && <p className="text-xs text-muted-foreground">{subtitulo}</p>}
      {vencido !== undefined && vencido > 0 && <p className="text-xs text-destructive">{formatarMoeda(vencido)} vencido</p>}
    </div>
  );
}

function Situacao({ lancamento }: { lancamento: Lancamento }) {
  if (lancamento.situacao === "Vencido") return <Badge variant="destructive">Vencido</Badge>;
  if (lancamento.situacao === "Aberto") return <Badge variant="outline">Em aberto</Badge>;

  return (
    <Badge variant="secondary">
      {lancamento.tipo === "Receita" ? "Recebido" : "Pago"}
      {lancamento.pedidoId && " (pedido)"}
    </Badge>
  );
}

function FormularioLancamento({
  lancamento,
  vencimentoSugerido,
  aoSalvar,
}: {
  lancamento: Lancamento | null;
  vencimentoSugerido: string;
  aoSalvar: () => void;
}) {
  const salvar = useSalvarLancamento();
  const clientes = useClientes();

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    const dados = {
      tipo: String(form.get("tipo")) as TipoLancamento,
      descricao: String(form.get("descricao")),
      categoria: String(form.get("categoria")),
      valor: Number(form.get("valor")),
      vencimento: String(form.get("vencimento")),
      clienteId: String(form.get("clienteId")) || null,
    };

    salvar.mutate(
      { id: lancamento?.id, dados },
      {
        onSuccess: () => {
          toast.success(lancamento ? "Lançamento atualizado." : "Lançamento registrado.");
          aoSalvar();
        },
      },
    );
  }

  return (
    <form onSubmit={enviar} className="space-y-4">
      <DialogHeader>
        <DialogTitle>{lancamento ? "Editar lançamento" : "Novo lançamento"}</DialogTitle>
      </DialogHeader>

      <div className="grid grid-cols-2 gap-3">
        <div className="space-y-2">
          <Label htmlFor="tipo">Tipo</Label>
          <NativeSelect id="tipo" name="tipo" defaultValue={lancamento?.tipo ?? "Despesa"} className="w-full">
            <NativeSelectOption value="Receita">Receita (entra)</NativeSelectOption>
            <NativeSelectOption value="Despesa">Despesa (sai)</NativeSelectOption>
          </NativeSelect>
        </div>
        <div className="space-y-2">
          <Label htmlFor="valor">Valor (R$)</Label>
          <Input id="valor" name="valor" type="number" step="0.01" min="0.01" defaultValue={lancamento?.valor} required />
        </div>
      </div>
      <div className="space-y-2">
        <Label htmlFor="descricao">Descrição</Label>
        <Input
          id="descricao"
          name="descricao"
          maxLength={150}
          placeholder="Aluguel da loja, conta de luz, comissão da venda"
          defaultValue={lancamento?.descricao}
          required
          autoFocus
        />
      </div>
      <div className="grid grid-cols-2 gap-3">
        <div className="space-y-2">
          <Label htmlFor="categoria">Categoria</Label>
          <Input id="categoria" name="categoria" list="categorias" maxLength={50} defaultValue={lancamento?.categoria} required />
          <datalist id="categorias">
            {CATEGORIAS.map((categoria) => (
              <option key={categoria} value={categoria} />
            ))}
          </datalist>
        </div>
        <div className="space-y-2">
          <Label htmlFor="vencimento">Vencimento</Label>
          <Input id="vencimento" name="vencimento" type="date" defaultValue={lancamento?.vencimento ?? vencimentoSugerido} required />
        </div>
      </div>
      <div className="space-y-2">
        <Label htmlFor="clienteId">Cliente (opcional)</Label>
        <NativeSelect id="clienteId" name="clienteId" defaultValue={lancamento?.clienteId ?? ""} className="w-full">
          <NativeSelectOption value="">Sem cliente</NativeSelectOption>
          {clientes.data?.map((cliente) => (
            <NativeSelectOption key={cliente.id} value={cliente.id}>
              {cliente.nome}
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
