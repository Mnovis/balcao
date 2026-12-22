"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { EntrarComoDemo } from "@/components/EntrarComoDemo";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { mensagensDeErro, postJson } from "@/lib/api";
import type { EmpresaDaSessao } from "@/lib/sessao";

type Credenciais = { email: string; senha: string };

export default function EntrarPage() {
  const router = useRouter();
  const [erros, setErros] = useState<string[]>([]);
  const [enviando, setEnviando] = useState(false);
  //Quem está em mais de uma empresa escolhe em qual entrar depois da senha
  const [escolha, setEscolha] = useState<{ credenciais: Credenciais; empresas: EmpresaDaSessao[] } | null>(null);

  async function entrar(credenciais: Credenciais, empresaId?: string) {
    setEnviando(true);
    try {
      const resposta = await postJson("/api/sessao", { ...credenciais, empresaId });

      if (!resposta.ok) {
        setErros(await mensagensDeErro(resposta));
        return;
      }

      const dados = (await resposta.json()) as { escolherEmpresa?: boolean; empresas?: EmpresaDaSessao[] };
      if (dados.escolherEmpresa) {
        setErros([]);
        setEscolha({ credenciais, empresas: dados.empresas ?? [] });
        return;
      }

      router.replace("/"); //a tela inicial escolhe pelo papel
      router.refresh();
    } finally {
      setEnviando(false);
    }
  }

  function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    entrar({ email: String(form.get("email")), senha: String(form.get("senha")) });
  }

  if (escolha) {
    return (
      <main className="flex flex-1 items-center justify-center p-6">
        <Card className="w-full max-w-sm">
          <CardHeader>
            <CardTitle className="text-xl">Escolha a empresa</CardTitle>
            <CardDescription>Você faz parte de mais de uma. Depois dá para trocar no topo da tela.</CardDescription>
          </CardHeader>
          <CardContent className="space-y-2">
            {escolha.empresas.map((empresa) => (
              <Button
                key={empresa.empresaId}
                variant="outline"
                className="w-full justify-between"
                disabled={enviando}
                onClick={() => entrar(escolha.credenciais, empresa.empresaId)}
              >
                <span>{empresa.empresa}</span>
                <span className="text-muted-foreground">{empresa.perfil}</span>
              </Button>
            ))}
            <ListaDeErros erros={erros} />
          </CardContent>
          <CardFooter className="mt-4">
            <Button variant="ghost" className="w-full" onClick={() => setEscolha(null)}>
              Voltar
            </Button>
          </CardFooter>
        </Card>
      </main>
    );
  }

  return (
    <main className="flex flex-1 flex-col items-center justify-center gap-8 p-6">
      <Card className="w-full max-w-sm">
        <CardHeader>
          <CardTitle className="text-xl">Entrar no Balcão</CardTitle>
          <CardDescription>Use o email e a senha da sua conta.</CardDescription>
        </CardHeader>
        <form onSubmit={enviar}>
          <CardContent className="space-y-4">
            <div className="space-y-2">
              <Label htmlFor="email">Email</Label>
              <Input id="email" name="email" type="email" autoComplete="email" required />
            </div>
            <div className="space-y-2">
              <div className="flex items-center justify-between">
                <Label htmlFor="senha">Senha</Label>
                <Link href="/esqueci-senha" className="text-xs text-muted-foreground underline underline-offset-4">
                  Esqueci minha senha
                </Link>
              </div>
              <Input id="senha" name="senha" type="password" autoComplete="current-password" required />
            </div>
            <ListaDeErros erros={erros} />
          </CardContent>
          <CardFooter className="mt-6 flex flex-col gap-3">
            <Button type="submit" className="w-full" disabled={enviando}>
              {enviando ? "Entrando..." : "Entrar"}
            </Button>
            <p className="text-sm text-muted-foreground">
              Ainda não tem conta?{" "}
              <Link href="/criar-conta" className="font-medium text-foreground underline underline-offset-4">
                Criar conta
              </Link>
            </p>
          </CardFooter>
        </form>
      </Card>
      <EntrarComoDemo />
    </main>
  );
}
