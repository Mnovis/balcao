"use client";

import { useQuery } from "@tanstack/react-query";
import { useParams, useRouter } from "next/navigation";
import { Suspense, useState } from "react";
import { ListaDeErros } from "@/components/ListaDeErros";
import { Providers } from "@/components/Providers";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { chamarApi, mensagensDeErro, mensagensDoErro, postJson } from "@/lib/api";
import { formatarDataHora } from "@/lib/formatar";

type ConvitePublico = {
  empresa: string;
  perfil: string;
  email: string;
  contaExistente: boolean;
  expiraEm: string;
};

//Página do link do e-mail. Não precisa de login: quem protege é o próprio token do link.
export default function ConvitePage() {
  return (
    <Providers>
      <main className="flex flex-1 items-center justify-center p-6">
        {/* O token vem da URL: o Next pede um Suspense em volta de quem lê a URL */}
        <Suspense fallback={<p className="text-muted-foreground">Carregando o convite...</p>}>
          <Convite />
        </Suspense>
      </main>
    </Providers>
  );
}

function Convite() {
  const { token } = useParams<{ token: string }>();
  const router = useRouter();
  const [erros, setErros] = useState<string[]>([]);
  const [enviando, setEnviando] = useState(false);

  const convite = useQuery({
    queryKey: ["convite", token],
    queryFn: () => chamarApi<ConvitePublico>(`/api/v1/convites/${encodeURIComponent(token)}`),
  });

  async function aceitar(evento: React.FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const form = new FormData(evento.currentTarget);

    setEnviando(true);
    try {
      const resposta = await postJson("/api/sessao/convite", {
        token,
        nome: form.get("nome") ?? undefined,
        senha: form.get("senha"),
      });

      if (!resposta.ok) {
        setErros(await mensagensDeErro(resposta));
        return;
      }

      router.replace("/"); //a tela inicial escolhe pelo papel
      router.refresh();
    } finally {
      setEnviando(false);
    }
  }

  if (convite.isPending) return <p className="text-muted-foreground">Carregando o convite...</p>;

  if (convite.isError) {
    return (
      <Card className="w-full max-w-sm">
        <CardHeader>
          <CardTitle className="text-xl">Convite indisponível</CardTitle>
          <CardDescription>{mensagensDoErro(convite.error).join(" ")}</CardDescription>
        </CardHeader>
        <CardContent className="text-sm text-muted-foreground">
          O link vale uma vez e por 7 dias. Peça um convite novo a quem chamou você.
        </CardContent>
      </Card>
    );
  }

  const { empresa, perfil, email, contaExistente, expiraEm } = convite.data;

  return (
    <Card className="w-full max-w-sm">
      <CardHeader>
        <CardTitle className="text-xl">Entrar na equipe da {empresa}</CardTitle>
        <CardDescription>
          Você foi convidado como <strong className="text-foreground">{perfil}</strong>. O convite vale até{" "}
          {formatarDataHora(expiraEm)}.
        </CardDescription>
      </CardHeader>
      <form onSubmit={aceitar}>
        <CardContent className="space-y-4">
          <div className="space-y-2">
            <Label htmlFor="email">Email</Label>
            <Input id="email" value={email} disabled readOnly />
          </div>
          {contaExistente ? (
            <p className="text-sm text-muted-foreground">
              Você já tem conta no Balcão. Confirme com a sua senha e a {empresa} entra na sua lista de empresas.
            </p>
          ) : (
            <div className="space-y-2">
              <Label htmlFor="nome">Seu nome</Label>
              <Input id="nome" name="nome" autoComplete="name" required minLength={3} />
            </div>
          )}
          <div className="space-y-2">
            <Label htmlFor="senha">{contaExistente ? "Sua senha" : "Crie uma senha"}</Label>
            <Input
              id="senha"
              name="senha"
              type="password"
              autoComplete={contaExistente ? "current-password" : "new-password"}
              required
            />
            {!contaExistente && (
              <p className="text-xs text-muted-foreground">
                Pelo menos 8 caracteres, com maiúscula, minúscula, número e símbolo.
              </p>
            )}
          </div>
          <ListaDeErros erros={erros} />
        </CardContent>
        <CardFooter className="mt-6">
          <Button type="submit" className="w-full" disabled={enviando}>
            {enviando ? "Entrando..." : "Aceitar convite"}
          </Button>
        </CardFooter>
      </form>
    </Card>
  );
}
