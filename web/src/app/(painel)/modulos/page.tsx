import { Suspense } from "react";
import { ListaDeModulos } from "@/app/(painel)/modulos/ListaDeModulos";
import { podeGerenciarModulos } from "@/lib/permissoes";
import { obterSessao } from "@/lib/sessao";

//O perfil vem do cookie de sessão, lido no servidor
async function Modulos() {
  const sessao = await obterSessao();
  return <ListaDeModulos podeAlterar={podeGerenciarModulos(sessao?.perfil)} />;
}

export default function ModulosPage() {
  return (
    <div className="mx-auto max-w-2xl space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Módulos</h1>
        <p className="text-sm text-muted-foreground">Ligue só o que a empresa usa. O menu se ajusta na hora.</p>
      </div>
      <Suspense fallback={<p className="text-muted-foreground">Carregando...</p>}>
        <Modulos />
      </Suspense>
    </div>
  );
}
