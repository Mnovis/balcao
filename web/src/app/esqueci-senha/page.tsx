"use client";

import Link from "next/link";
import { useState } from "react";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { mensagensDeErro, postJson } from "@/lib/api";

export default function EsqueciSenhaPage() {
  const [erros, setErros] = useState<string[]>([]);
  const [enviando, setEnviando] = useState(false);
  const [aviso, setAviso] = useState<string | null>(null);

  async function enviar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);

    setEnviando(true);
    try {
      const resposta = await postJson("/api/v1/usuarios/esqueci-senha", { email: form.get("email") });

      if (!resposta.ok) {
        setErros(await mensagensDeErro(resposta));
        return;
      }

      setErros([]);
      setAviso(((await resposta.json()) as { mensagem: string }).mensagem);
    } finally {
      setEnviando(false);
    }
  }

  return (
    <main className="flex flex-1 items-center justify-center p-6">
      <Card className="w-full max-w-sm">
        <CardHeader>
          <CardTitle className="text-xl">Esqueci minha senha</CardTitle>
          <CardDescription>Mandamos um link para o seu email. Ele vale por 1 hora.</CardDescription>
        </CardHeader>
        {aviso ? (
          <CardContent className="space-y-4">
            <p className="rounded-md bg-muted p-3 text-sm">{aviso}</p>
            <Link href="/entrar" className="text-sm font-medium underline underline-offset-4">
              Voltar para o login
            </Link>
          </CardContent>
        ) : (
          <form onSubmit={enviar}>
            <CardContent className="space-y-4">
              <div className="space-y-2">
                <Label htmlFor="email">Email</Label>
                <Input id="email" name="email" type="email" autoComplete="email" required />
              </div>
              <ListaDeErros erros={erros} />
            </CardContent>
            <CardFooter className="mt-6 flex flex-col gap-3">
              <Button type="submit" className="w-full" disabled={enviando}>
                {enviando ? "Enviando..." : "Mandar o link"}
              </Button>
              <Link href="/entrar" className="text-sm text-muted-foreground underline underline-offset-4">
                Voltar para o login
              </Link>
            </CardFooter>
          </form>
        )}
      </Card>
    </main>
  );
}
