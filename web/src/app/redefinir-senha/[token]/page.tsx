"use client";

import Link from "next/link";
import { useParams } from "next/navigation";
import { Suspense, useState } from "react";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Button, buttonVariants } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { mensagensDeErro, postJson } from "@/lib/api";
import { cn } from "@/lib/utils";

//Página do link do e-mail de senha nova. Não precisa de login: quem protege é o token do link.
export default function RedefinirSenhaPage() {
  return (
    <main className="flex flex-1 items-center justify-center p-6">
      {/* O token vem da URL: o Next pede um Suspense em volta de quem lê a URL */}
      <Suspense>
        <RedefinirSenha />
      </Suspense>
    </main>
  );
}

function RedefinirSenha() {
  const { token } = useParams<{ token: string }>();
  const [erros, setErros] = useState<string[]>([]);
  const [enviando, setEnviando] = useState(false);
  const [pronto, setPronto] = useState(false);

  async function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);

    if (form.get("senha") !== form.get("confirmacao")) {
      setErros(["As duas senhas precisam ser iguais."]);
      return;
    }

    setEnviando(true);
    try {
      const resposta = await postJson("/api/v1/usuarios/redefinir-senha", { token, senha: form.get("senha") });

      if (!resposta.ok) {
        setErros(await mensagensDeErro(resposta));
        return;
      }

      setPronto(true);
    } finally {
      setEnviando(false);
    }
  }

  if (pronto) {
    return (
      <Card className="w-full max-w-sm">
        <CardHeader>
          <CardTitle className="text-xl">Senha alterada</CardTitle>
          <CardDescription>Entre com a senha nova.</CardDescription>
        </CardHeader>
        <CardFooter>
          <Link href="/entrar" className={cn(buttonVariants(), "w-full")}>
            Entrar
          </Link>
        </CardFooter>
      </Card>
    );
  }

  return (
    <Card className="w-full max-w-sm">
      <CardHeader>
        <CardTitle className="text-xl">Criar senha nova</CardTitle>
        <CardDescription>Pelo menos 8 caracteres, com maiúscula, minúscula, número e símbolo.</CardDescription>
      </CardHeader>
      <form onSubmit={enviar}>
        <CardContent className="space-y-4">
          <div className="space-y-2">
            <Label htmlFor="senha">Senha nova</Label>
            <Input id="senha" name="senha" type="password" autoComplete="new-password" required />
          </div>
          <div className="space-y-2">
            <Label htmlFor="confirmacao">Repita a senha</Label>
            <Input id="confirmacao" name="confirmacao" type="password" autoComplete="new-password" required />
          </div>
          <ListaDeErros erros={erros} />
        </CardContent>
        <CardFooter className="mt-6">
          <Button type="submit" className="w-full" disabled={enviando}>
            {enviando ? "Salvando..." : "Salvar senha nova"}
          </Button>
        </CardFooter>
      </form>
    </Card>
  );
}
