"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { toast } from "sonner";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { mensagensDeErro, postJson } from "@/lib/api";

const SEGMENTOS = ["Hamburgueria", "Academia", "Material de construção", "Imobiliária", "Salão de beleza", "Mercado"];

export default function CriarContaPage() {
  const router = useRouter();
  const [erros, setErros] = useState<string[]>([]);
  const [enviando, setEnviando] = useState(false);

  async function criarConta(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);
    const email = form.get("email");
    const senha = form.get("senha");

    setEnviando(true);
    try {
      //Cria a empresa e o usuário Dono (rota pública da API, repassada pelo Next)
      const conta = await postJson("/api/v1/empresas/criar", {
        nomeEmpresa: form.get("nomeEmpresa"),
        segmento: form.get("segmento"),
        nome: form.get("nome"),
        email,
        senha,
      });

      if (!conta.ok) {
        setErros(await mensagensDeErro(conta));
        return;
      }

      //Conta criada: já entra direto, sem pedir a senha de novo
      const sessao = await postJson("/api/sessao", { email, senha });
      if (!sessao.ok) {
        router.replace("/entrar");
        return;
      }

      toast.success("Conta criada! Bem-vindo ao Balcão.");
      router.replace("/modulos"); //a conta nasce com os módulos desligados: o primeiro passo é escolher
      router.refresh();
    } finally {
      setEnviando(false);
    }
  }

  return (
    <main className="flex flex-1 items-center justify-center p-6">
      <Card className="w-full max-w-md">
        <CardHeader>
          <CardTitle className="text-xl">Criar conta</CardTitle>
          <CardDescription>Cadastre a sua empresa. Você será o Dono da conta.</CardDescription>
        </CardHeader>
        <form onSubmit={criarConta}>
          <CardContent className="space-y-4">
            <div className="space-y-2">
              <Label htmlFor="nomeEmpresa">Nome da empresa</Label>
              <Input id="nomeEmpresa" name="nomeEmpresa" required />
            </div>
            <div className="space-y-2">
              <Label htmlFor="segmento">Segmento</Label>
              <Input id="segmento" name="segmento" list="segmentos" placeholder="Ex.: Hamburgueria" required />
              <datalist id="segmentos">
                {SEGMENTOS.map((segmento) => (
                  <option key={segmento} value={segmento} />
                ))}
              </datalist>
            </div>
            <div className="space-y-2">
              <Label htmlFor="nome">Seu nome</Label>
              <Input id="nome" name="nome" autoComplete="name" required />
            </div>
            <div className="space-y-2">
              <Label htmlFor="email">Email</Label>
              <Input id="email" name="email" type="email" autoComplete="email" required />
            </div>
            <div className="space-y-2">
              <Label htmlFor="senha">Senha</Label>
              <Input id="senha" name="senha" type="password" autoComplete="new-password" required />
              <p className="text-xs text-muted-foreground">
                No mínimo 8 caracteres, com letra minúscula, maiúscula, número e caractere especial.
              </p>
            </div>
            <ListaDeErros erros={erros} />
          </CardContent>
          <CardFooter className="mt-6 flex flex-col gap-3">
            <Button type="submit" className="w-full" disabled={enviando}>
              {enviando ? "Criando..." : "Criar conta"}
            </Button>
            <p className="text-sm text-muted-foreground">
              Já tem conta?{" "}
              <Link href="/entrar" className="font-medium text-foreground underline underline-offset-4">
                Entrar
              </Link>
            </p>
          </CardFooter>
        </form>
      </Card>
    </main>
  );
}
