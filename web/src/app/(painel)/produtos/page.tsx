"use client";

import { useState } from "react";
import { toast } from "sonner";
import { ExigeModulo } from "@/components/ExigeModulo";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useModuloLigado } from "@/hooks/useModulos";
import { useSessao } from "@/hooks/useSessao";
import {
  type Produto,
  type TipoMovimento,
  useAlterarSituacaoProduto,
  useLancarMovimento,
  useMovimentos,
  useProdutos,
  useSalvarProduto,
} from "@/hooks/useProdutos";
import { mensagensDoErro } from "@/lib/api";
import { formatarDataHora, formatarMoeda, formatarQuantidade } from "@/lib/formatar";
import { podeEditarEstoque } from "@/lib/permissoes";

export default function ProdutosPage() {
  return (
    <ExigeModulo modulos={["Pedidos", "Estoque"]}>
      <Produtos />
    </ExigeModulo>
  );
}

function Produtos() {
  const produtos = useProdutos();
  //O Atendente só consulta: os botões de cadastrar, editar e lançar nem aparecem
  const podeEditar = podeEditarEstoque(useSessao().data?.perfil);
  //Sem o módulo Estoque, o produto é só catálogo de venda: sem saldo nem movimentos
  const comEstoque = useModuloLigado("Estoque");
  const alterarSituacao = useAlterarSituacaoProduto();
  //null: janela fechada; "novo": cadastro; Produto: edição desse produto
  const [editando, setEditando] = useState<Produto | "novo" | null>(null);
  const [estoqueDe, setEstoqueDe] = useState<Produto | null>(null);

  function alternarSituacao(produto: Produto) {
    alterarSituacao.mutate(
      { id: produto.id, ativo: !produto.ativo },
      {
        onSuccess: () => toast.success(produto.ativo ? "Produto desativado." : "Produto reativado."),
        onError: (erro) => toast.error(mensagensDoErro(erro).join(" ")),
      },
    );
  }

  return (
    <div className="mx-auto max-w-6xl space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-semibold">Produtos</h1>
        {podeEditar && <Button onClick={() => setEditando("novo")}>Novo produto</Button>}
      </div>

      {produtos.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {produtos.isError && <ListaDeErros erros={mensagensDoErro(produtos.error)} />}

      {produtos.data && produtos.data.length === 0 && (
        <p className="rounded-lg border border-dashed p-8 text-center text-muted-foreground">
          Nenhum produto cadastrado ainda.{podeEditar && <> Clique em &quot;Novo produto&quot; para começar.</>}
        </p>
      )}

      {produtos.data && produtos.data.length > 0 && (
        <div className="rounded-lg border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Produto</TableHead>
                <TableHead className="text-right">Preço</TableHead>
                {comEstoque && <TableHead className="text-right">Saldo</TableHead>}
                <TableHead>Situação</TableHead>
                <TableHead className="text-right">Ações</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {produtos.data.map((produto) => (
                <TableRow key={produto.id} className={produto.ativo ? undefined : "text-muted-foreground"}>
                  <TableCell>
                    <span className="font-medium">{produto.nome}</span>
                    {produto.sku && <span className="ml-2 text-xs text-muted-foreground">{produto.sku}</span>}
                  </TableCell>
                  <TableCell className="text-right tabular-nums">{formatarMoeda(produto.preco)}</TableCell>
                  {comEstoque && (
                  <TableCell className="text-right tabular-nums">
                    {produto.saldo === null ? (
                      <span className="text-muted-foreground">não controla</span>
                    ) : (
                      <>
                        {formatarQuantidade(produto.saldo)} {produto.unidade}
                        {produto.estoqueBaixo && (
                          <Badge variant="destructive" className="ml-2">
                            Estoque baixo
                          </Badge>
                        )}
                      </>
                    )}
                  </TableCell>
                  )}
                  <TableCell>
                    <Badge variant={produto.ativo ? "secondary" : "outline"}>{produto.ativo ? "Ativo" : "Desativado"}</Badge>
                  </TableCell>
                  <TableCell className="space-x-2 text-right whitespace-nowrap">
                    {comEstoque && produto.controlaEstoque && (
                      <Button variant="outline" size="sm" onClick={() => setEstoqueDe(produto)}>
                        Estoque
                      </Button>
                    )}
                    {podeEditar && (
                      <>
                        <Button variant="outline" size="sm" onClick={() => setEditando(produto)}>
                          Editar
                        </Button>
                        <Button variant="ghost" size="sm" onClick={() => alternarSituacao(produto)} disabled={alterarSituacao.isPending}>
                          {produto.ativo ? "Desativar" : "Reativar"}
                        </Button>
                      </>
                    )}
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
            <FormularioProduto
              //key nova a cada abertura: o formulário começa limpo ou com os dados do produto
              key={editando === "novo" ? "novo" : editando.id}
              produto={editando === "novo" ? null : editando}
              aoSalvar={() => setEditando(null)}
            />
          )}
        </DialogContent>
      </Dialog>

      <Dialog open={estoqueDe !== null} onOpenChange={(aberta) => !aberta && setEstoqueDe(null)}>
        <DialogContent className="sm:max-w-2xl">
          {estoqueDe !== null && <EstoqueDoProduto key={estoqueDe.id} produto={estoqueDe} podeLancar={podeEditar} />}
        </DialogContent>
      </Dialog>
    </div>
  );
}

//Campo vazio vira null; o resto vira número (o navegador já entrega com ponto)
function numeroOuNulo(valor: FormDataEntryValue | null): number | null {
  const texto = String(valor ?? "").trim();
  return texto === "" ? null : Number(texto);
}

function FormularioProduto({ produto, aoSalvar }: { produto: Produto | null; aoSalvar: () => void }) {
  const salvar = useSalvarProduto();

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    const dados = {
      nome: String(form.get("nome")),
      sku: String(form.get("sku")),
      preco: numeroOuNulo(form.get("preco")) ?? 0,
      custo: numeroOuNulo(form.get("custo")),
      unidade: String(form.get("unidade")),
      estoqueMinimo: numeroOuNulo(form.get("estoqueMinimo")) ?? 0,
      controlaEstoque: form.get("controlaEstoque") === "on",
    };

    salvar.mutate(
      { id: produto?.id, dados },
      {
        onSuccess: () => {
          toast.success(produto ? "Produto atualizado." : "Produto cadastrado.");
          aoSalvar();
        },
      },
    );
  }

  return (
    <form onSubmit={enviar} className="space-y-4">
      <DialogHeader>
        <DialogTitle>{produto ? "Editar produto" : "Novo produto"}</DialogTitle>
      </DialogHeader>

      <div className="space-y-2">
        <Label htmlFor="nome">Nome</Label>
        <Input id="nome" name="nome" defaultValue={produto?.nome} required autoFocus />
      </div>
      <div className="grid grid-cols-2 gap-3">
        <div className="space-y-2">
          <Label htmlFor="sku">SKU (opcional)</Label>
          <Input id="sku" name="sku" maxLength={40} defaultValue={produto?.sku ?? ""} />
        </div>
        <div className="space-y-2">
          <Label htmlFor="unidade">Unidade</Label>
          <Input id="unidade" name="unidade" placeholder="un, kg, saco" maxLength={10} defaultValue={produto?.unidade ?? "un"} required />
        </div>
        <div className="space-y-2">
          <Label htmlFor="preco">Preço de venda (R$)</Label>
          <Input id="preco" name="preco" type="number" min="0" step="0.01" defaultValue={produto?.preco} required />
        </div>
        <div className="space-y-2">
          <Label htmlFor="custo">Custo (R$, opcional)</Label>
          <Input id="custo" name="custo" type="number" min="0" step="0.01" defaultValue={produto?.custo ?? ""} />
        </div>
      </div>
      <label className="flex items-center gap-2 text-sm">
        <input type="checkbox" name="controlaEstoque" defaultChecked={produto?.controlaEstoque ?? true} className="size-4" />
        Controla estoque (desmarque para itens feitos na hora, como um lanche)
      </label>
      <div className="space-y-2">
        <Label htmlFor="estoqueMinimo">Estoque mínimo</Label>
        <Input id="estoqueMinimo" name="estoqueMinimo" type="number" min="0" step="0.001" defaultValue={produto?.estoqueMinimo ?? 0} />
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

const NOMES_TIPO: Record<TipoMovimento, string> = { Entrada: "Entrada", Saida: "Saída", Ajuste: "Ajuste" };

function EstoqueDoProduto({ produto, podeLancar }: { produto: Produto; podeLancar: boolean }) {
  const movimentos = useMovimentos(produto.id);
  const lancar = useLancarMovimento(produto.id);
  const [tipo, setTipo] = useState<TipoMovimento>("Entrada");

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const formulario = evento.currentTarget;
    const form = new FormData(formulario);

    lancar.mutate(
      { tipo, quantidade: numeroOuNulo(form.get("quantidade")) ?? 0, motivo: String(form.get("motivo")) },
      {
        onSuccess: (movimento) => {
          toast.success(`Saldo agora: ${formatarQuantidade(movimento.saldoApos)} ${produto.unidade}.`);
          formulario.reset();
        },
      },
    );
  }

  return (
    <div className="space-y-4">
      <DialogHeader>
        <DialogTitle>Estoque: {produto.nome}</DialogTitle>
        <DialogDescription>O saldo é a soma de todos os movimentos abaixo.</DialogDescription>
      </DialogHeader>

      {podeLancar && (
        <form onSubmit={enviar} className="grid grid-cols-[auto_8rem_1fr_auto] items-end gap-2">
          <div className="space-y-2">
            <Label htmlFor="tipo">Tipo</Label>
            <NativeSelect id="tipo" value={tipo} onChange={(e) => setTipo(e.target.value as TipoMovimento)}>
              <NativeSelectOption value="Entrada">Entrada</NativeSelectOption>
              <NativeSelectOption value="Saida">Saída</NativeSelectOption>
              <NativeSelectOption value="Ajuste">Ajuste (+ ou −)</NativeSelectOption>
            </NativeSelect>
          </div>
          <div className="space-y-2">
            <Label htmlFor="quantidade">Quantidade</Label>
            <Input id="quantidade" name="quantidade" type="number" step="0.001" min={tipo === "Ajuste" ? undefined : "0.001"} required />
          </div>
          <div className="space-y-2">
            <Label htmlFor="motivo">Motivo</Label>
            <Input id="motivo" name="motivo" maxLength={200} placeholder="Compra do fornecedor, contagem..." />
          </div>
          <Button type="submit" disabled={lancar.isPending}>
            {lancar.isPending ? "Lançando..." : "Lançar"}
          </Button>
        </form>
      )}

      {lancar.isError && <ListaDeErros erros={mensagensDoErro(lancar.error)} />}
      {movimentos.isError && <ListaDeErros erros={mensagensDoErro(movimentos.error)} />}

      {movimentos.data && movimentos.data.length === 0 && (
        <p className="text-sm text-muted-foreground">{podeLancar ? "Nenhum movimento ainda. Lance a primeira entrada." : "Nenhum movimento ainda."}</p>
      )}

      {movimentos.data && movimentos.data.length > 0 && (
        <div className="max-h-72 overflow-y-auto rounded-lg border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Quando</TableHead>
                <TableHead>Tipo</TableHead>
                <TableHead className="text-right">Quantidade</TableHead>
                <TableHead>Motivo</TableHead>
                <TableHead className="text-right">Saldo</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {movimentos.data.map((movimento) => (
                <TableRow key={movimento.id}>
                  <TableCell className="whitespace-nowrap">{formatarDataHora(movimento.dataCadastro)}</TableCell>
                  <TableCell>{NOMES_TIPO[movimento.tipo]}</TableCell>
                  <TableCell className={`text-right tabular-nums ${movimento.quantidade < 0 ? "text-destructive" : ""}`}>
                    {movimento.quantidade > 0 ? "+" : ""}
                    {formatarQuantidade(movimento.quantidade)}
                  </TableCell>
                  <TableCell className="text-muted-foreground">{movimento.motivo ?? "—"}</TableCell>
                  <TableCell className="text-right tabular-nums">{formatarQuantidade(movimento.saldoApos)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}
    </div>
  );
}
