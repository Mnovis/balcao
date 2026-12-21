"use client";

import { ListaDeErros } from "@/components/ListaDeErros";
import { Badge } from "@/components/ui/badge";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useEmpresasDaPlataforma } from "@/hooks/useAdmin";
import { mensagensDoErro } from "@/lib/api";
import { formatarData } from "@/lib/formatar";

//Só leitura: quem cuida da plataforma vê as empresas, o plano e o tamanho, nunca os dados de negócio
export default function AdminPage() {
  const empresas = useEmpresasDaPlataforma();

  return (
    <div className="mx-auto max-w-5xl space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Empresas</h1>
        <p className="text-sm text-muted-foreground">Todas as empresas da plataforma, com plano e tamanho.</p>
      </div>

      {empresas.isPending && <p className="text-muted-foreground">Carregando...</p>}
      {empresas.isError && <ListaDeErros erros={mensagensDoErro(empresas.error)} />}

      {empresas.data && (
        <div className="rounded-lg border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Empresa</TableHead>
                <TableHead>Segmento</TableHead>
                <TableHead>Desde</TableHead>
                <TableHead>Plano</TableHead>
                <TableHead>Válido até</TableHead>
                <TableHead className="text-right">Pessoas</TableHead>
                <TableHead className="text-right">Módulos</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {empresas.data.map((empresa) => (
                <TableRow key={empresa.id}>
                  <TableCell className="font-medium">{empresa.nome}</TableCell>
                  <TableCell>{empresa.segmento}</TableCell>
                  <TableCell>{formatarData(empresa.dataCadastro)}</TableCell>
                  <TableCell>
                    <Badge variant={empresa.plano === "Pro" ? "default" : "secondary"}>
                      {empresa.plano === "Pro" ? "Pro" : "Grátis"}
                    </Badge>
                    {empresa.status && empresa.status !== "Ativa" && (
                      <span className="ml-2 text-sm text-muted-foreground">{empresa.status}</span>
                    )}
                  </TableCell>
                  <TableCell>
                    {empresa.validaAte ? formatarData(empresa.validaAte) : empresa.plano === "Pro" ? "Cortesia" : "—"}
                  </TableCell>
                  <TableCell className="text-right">{empresa.pessoas}</TableCell>
                  <TableCell className="text-right">{empresa.modulosLigados} de 5</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}
    </div>
  );
}
