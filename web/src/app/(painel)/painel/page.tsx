"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { Bar, BarChart, CartesianGrid, LabelList, XAxis, YAxis } from "recharts";
import { ListaDeErros } from "@/components/ListaDeErros";
import { buttonVariants } from "@/components/ui/button";
import { type ChartConfig, ChartContainer, ChartTooltip, ChartTooltipContent } from "@/components/ui/chart";
import { Input } from "@/components/ui/input";
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useModuloLigado } from "@/hooks/useModulos";
import { usePainel } from "@/hooks/usePainel";
import { mensagensDoErro } from "@/lib/api";
import { formatarDiaDoCalendario, hojeEmBrasilia } from "@/lib/datas";
import { formatarDataHora, formatarMoeda, formatarQuantidade } from "@/lib/formatar";
import { type Atalho, diaCurto, periodoDoAtalho, variacao } from "@/lib/painel";

const ATALHOS: { valor: Atalho | "livre"; texto: string }[] = [
  { valor: "7dias", texto: "Últimos 7 dias" },
  { valor: "30dias", texto: "Últimos 30 dias" },
  { valor: "esteMes", texto: "Este mês" },
  { valor: "mesPassado", texto: "Mês passado" },
  { valor: "livre", texto: "Escolher datas" },
];

const NOMES_DOS_STATUS: Record<string, string> = {
  Recebido: "Recebido",
  EmPreparo: "Em preparo",
  Pronto: "Pronto",
  Entregue: "Entregue",
  Cancelado: "Cancelado",
};

//Uma série só em cada gráfico: o mesmo azul (--chart-1) em todos
const CONFIG = {
  valor: { label: "Faturamento", color: "var(--chart-1)" },
  quantidade: { label: "Quantidade", color: "var(--chart-1)" },
  ocupacao: { label: "Ocupação", color: "var(--chart-1)" },
} satisfies ChartConfig;

export default function PainelPage() {
  const router = useRouter();
  const ligado = useModuloLigado("Relatorios");

  //Relatórios desligado: a tela inicial do Dono e do Gerente volta a ser a de clientes
  useEffect(() => {
    if (ligado === false) router.replace("/clientes");
  }, [ligado, router]);

  if (ligado !== true) return <p className="text-muted-foreground">Carregando...</p>;
  return <Painel />;
}

function Painel() {
  //Hoje é lido uma vez, ao abrir a página: os atalhos de período saem dele
  const [hoje] = useState(() => hojeEmBrasilia(new Date()));
  const [atalho, setAtalho] = useState<Atalho | "livre">("30dias");
  const [livre, setLivre] = useState(() => periodoDoAtalho("30dias", hoje));
  const periodo = atalho === "livre" ? livre : periodoDoAtalho(atalho, hoje);

  const painel = usePainel(periodo.de, periodo.ate);
  const dados = painel.data;
  const dias = dados ? Math.round((Date.parse(dados.ate) - Date.parse(dados.de)) / 86_400_000) + 1 : 0;

  return (
    <div className="mx-auto max-w-6xl space-y-4">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold">Painel</h1>
          <p className="text-sm text-muted-foreground">
            {dados ? `Atualizado às ${formatarDataHora(dados.calculadoEm).slice(-5)}` : "Os números da empresa no período."}
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <NativeSelect aria-label="Período" value={atalho} onChange={(e) => setAtalho(e.target.value as Atalho | "livre")}>
            {ATALHOS.map((a) => (
              <NativeSelectOption key={a.valor} value={a.valor}>
                {a.texto}
              </NativeSelectOption>
            ))}
          </NativeSelect>
          {atalho === "livre" && (
            <>
              <Input type="date" aria-label="De" className="w-40" value={livre.de} max={livre.ate}
                onChange={(e) => setLivre({ ...livre, de: e.target.value })} />
              <Input type="date" aria-label="Até" className="w-40" value={livre.ate} min={livre.de}
                onChange={(e) => setLivre({ ...livre, ate: e.target.value })} />
            </>
          )}
          {dados?.faturamento && <BotaoCsv arquivo="lancamentos" texto="Lançamentos (CSV)" de={periodo.de} ate={periodo.ate} />}
          {dados?.pedidos && <BotaoCsv arquivo="pedidos" texto="Pedidos (CSV)" de={periodo.de} ate={periodo.ate} />}
        </div>
      </div>

      {painel.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {painel.isError && <ListaDeErros erros={mensagensDoErro(painel.error)} />}

      {dados && (
        <>
          <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
            {dados.faturamento && (
              <Numero titulo="Faturamento" valor={formatarMoeda(dados.faturamento.total)}
                variacao={variacao(dados.faturamento.total, dados.faturamento.totalAnterior)} dias={dias} />
            )}
            {dados.pedidos && (
              <Numero titulo="Pedidos entregues" valor={String(dados.pedidos.entregues)}
                variacao={variacao(dados.pedidos.entregues, dados.pedidos.entreguesAnterior)} dias={dias} />
            )}
            {dados.agenda && (
              <Numero titulo="Ocupação da agenda" valor={porcentagem(dados.agenda.ocupacao)}
                variacao={variacao(dados.agenda.ocupacao, dados.agenda.ocupacaoAnterior)} dias={dias} />
            )}
            <Numero titulo="Clientes novos" valor={String(dados.clientes.novos)}
              variacao={variacao(dados.clientes.novos, dados.clientes.novosAnterior)} dias={dias} />
          </div>

          <div className="grid gap-4 lg:grid-cols-2">
            {dados.faturamento && (
              <Bloco titulo="Faturamento por dia" subtitulo="Receitas recebidas no financeiro, pelo dia do pagamento" className="lg:col-span-2">
                <GraficoPorDia dados={dados.faturamento.porDia} chave="valor" formatar={formatarMoeda} vazio="Nenhuma receita recebida no período." />
              </Bloco>
            )}

            {dados.pedidos && (
              <Bloco titulo="Pedidos por status" subtitulo="Pedidos feitos no período (orçamentos ficam de fora)">
                <GraficoDeBarrasDeitadas
                  dados={dados.pedidos.porStatus.map((s) => ({ nome: NOMES_DOS_STATUS[s.status] ?? s.status, quantidade: s.quantidade }))}
                  chave="quantidade" formatar={String} vazio="Nenhum pedido no período." />
              </Bloco>
            )}

            {dados.pedidos && (
              <Bloco titulo="Mais vendidos" subtitulo="Os 5 que mais faturaram em pedidos entregues">
                {dados.pedidos.maisVendidos.length === 0 ? (
                  <Vazio texto="Nenhum pedido entregue no período." />
                ) : (
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>Produto</TableHead>
                        <TableHead className="text-right">Qtd.</TableHead>
                        <TableHead className="text-right">Valor</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {dados.pedidos.maisVendidos.map((p) => (
                        <TableRow key={p.nome}>
                          <TableCell className="whitespace-normal">{p.nome}</TableCell>
                          <TableCell className="text-right tabular-nums">{formatarQuantidade(p.quantidade)}</TableCell>
                          <TableCell className="text-right tabular-nums">{formatarMoeda(p.valor)}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                )}
              </Bloco>
            )}

            {dados.agenda && (
              <Bloco titulo="Ocupação da agenda"
                subtitulo={`Horas marcadas sobre as abertas (8h às 20h, segunda a sábado): ${formatarQuantidade(dados.agenda.horasMarcadas)} de ${formatarQuantidade(dados.agenda.horasAbertas)} horas`}>
                <GraficoDeBarrasDeitadas dados={dados.agenda.porRecurso} chave="ocupacao" formatar={porcentagem}
                  dominio={[0, 1]} vazio="Nenhum recurso cadastrado na agenda." />
              </Bloco>
            )}

            <Bloco titulo="Clientes novos por dia" subtitulo="Clientes cadastrados no período">
              <GraficoPorDia dados={dados.clientes.porDia} chave="quantidade" formatar={String} vazio="Nenhum cliente novo no período." />
            </Bloco>
          </div>
        </>
      )}
    </div>
  );
}

function porcentagem(fracao: number): string {
  return fracao.toLocaleString("pt-BR", { style: "percent", maximumFractionDigits: 0 });
}

//Download pelo repasse do Next: o nome do arquivo vem da API no Content-Disposition
function BotaoCsv({ arquivo, texto, de, ate }: { arquivo: string; texto: string; de: string; ate: string }) {
  return (
    <a href={`/api/v1/relatorios/${arquivo}.csv?de=${de}&ate=${ate}`} className={buttonVariants({ variant: "outline" })}>
      {texto}
    </a>
  );
}

function Numero({ titulo, valor, variacao, dias }: { titulo: string; valor: string; variacao: string | null; dias: number }) {
  return (
    <div className="rounded-lg border p-4">
      <p className="text-sm text-muted-foreground">{titulo}</p>
      <p className="text-2xl font-semibold tabular-nums">{valor}</p>
      <p className="text-xs text-muted-foreground">{variacao ? `${variacao} que os ${dias} dias anteriores` : `nada nos ${dias} dias anteriores`}</p>
    </div>
  );
}

function Bloco({ titulo, subtitulo, className, children }: { titulo: string; subtitulo: string; className?: string; children: React.ReactNode }) {
  return (
    <section className={`min-w-0 space-y-3 rounded-lg border p-4 ${className ?? ""}`}>
      <div>
        <h2 className="font-medium">{titulo}</h2>
        <p className="text-xs text-muted-foreground">{subtitulo}</p>
      </div>
      {children}
    </section>
  );
}

function Vazio({ texto }: { texto: string }) {
  return <p className="rounded-md border border-dashed p-6 text-center text-sm text-muted-foreground">{texto}</p>;
}

//Barras em pé, um dia por barra, com a tabela dos mesmos números logo abaixo (para quem não enxerga o gráfico)
function GraficoPorDia<C extends "valor" | "quantidade">({
  dados,
  chave,
  formatar,
  vazio,
}: {
  dados: ({ dia: string } & Record<C, number>)[];
  chave: C;
  formatar: (valor: number) => string;
  vazio: string;
}) {
  if (dados.every((d) => d[chave] === 0)) return <Vazio texto={vazio} />;

  return (
    <>
      <ChartContainer config={CONFIG} className="h-56 w-full">
        <BarChart data={dados} margin={{ left: 4, right: 4 }} barCategoryGap={2}>
          <CartesianGrid vertical={false} />
          <XAxis dataKey="dia" tickFormatter={diaCurto} tickLine={false} axisLine={false} minTickGap={24} />
          <YAxis width={chave === "valor" ? 72 : 32} tickLine={false} axisLine={false} allowDecimals={false}
            tickFormatter={(v: number) => (chave === "valor" ? formatarMoeda(v).replace(",00", "") : String(v))} />
          <ChartTooltip cursor={{ fill: "var(--muted)" }}
            content={<ChartTooltipContent labelFormatter={(_, itens) => formatarDiaDoCalendario(String(itens?.[0]?.payload?.dia ?? ""))}
              formatter={(valor) => <span className="font-medium tabular-nums">{formatar(Number(valor))}</span>} />} />
          <Bar dataKey={chave} fill={`var(--color-${chave})`} radius={[4, 4, 0, 0]} isAnimationActive={false} />
        </BarChart>
      </ChartContainer>
      <details className="text-sm">
        <summary className="cursor-pointer text-muted-foreground">Ver em tabela</summary>
        <Table>
          <TableBody>
            {dados.filter((d) => d[chave] !== 0).map((d) => (
              <TableRow key={d.dia}>
                <TableCell>{formatarDiaDoCalendario(d.dia)}</TableCell>
                <TableCell className="text-right tabular-nums">{formatar(d[chave])}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </details>
    </>
  );
}

//Barras deitadas, uma por item, com o número escrito na ponta de cada uma
function GraficoDeBarrasDeitadas<C extends "quantidade" | "ocupacao">({
  dados,
  chave,
  formatar,
  dominio,
  vazio,
}: {
  dados: ({ nome: string } & Record<C, number>)[];
  chave: C;
  formatar: (valor: number) => string;
  dominio?: [number, number];
  vazio: string;
}) {
  if (dados.length === 0) return <Vazio texto={vazio} />;

  return (
    <ChartContainer config={CONFIG} className="w-full" style={{ height: dados.length * 36 + 16 }}>
      <BarChart data={dados} layout="vertical" margin={{ left: 4, right: 48 }} barCategoryGap={6}>
        <XAxis type="number" hide domain={dominio ?? [0, "dataMax"]} />
        <YAxis type="category" dataKey="nome" width={110} tickLine={false} axisLine={false} />
        <Bar dataKey={chave} fill={`var(--color-${chave})`} radius={[0, 4, 4, 0]} minPointSize={2} isAnimationActive={false}>
          <LabelList dataKey={chave} position="right" className="fill-foreground tabular-nums" formatter={(v) => formatar(Number(v))} />
        </Bar>
      </BarChart>
    </ChartContainer>
  );
}
