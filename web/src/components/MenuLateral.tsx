"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { type NomeModulo, useModulos } from "@/hooks/useModulos";
import {
  ehAdministrador,
  podeGerenciarEquipe,
  podeGerenciarModulos,
  podeGerenciarPlano,
  podeVerRelatorios,
} from "@/lib/permissoes";
import { cn } from "@/lib/utils";

type ItemMenu = {
  href: string;
  texto: string;
  modulos?: NomeModulo[]; //some do menu quando todos estes módulos estão desligados
  permitido?: (perfil?: string) => boolean; //some para quem o papel não deixa usar
};

const ITENS: ItemMenu[] = [
  { href: "/painel", texto: "Painel", modulos: ["Relatorios"], permitido: podeVerRelatorios },
  { href: "/clientes", texto: "Clientes" },
  { href: "/pedidos", texto: "Pedidos", modulos: ["Pedidos"] },
  { href: "/produtos", texto: "Produtos", modulos: ["Pedidos", "Estoque"] },
  { href: "/agenda", texto: "Agenda", modulos: ["Agenda"] },
  { href: "/financeiro", texto: "Financeiro", modulos: ["Financeiro"] },
  { href: "/equipe", texto: "Equipe", permitido: podeGerenciarEquipe },
  { href: "/modulos", texto: "Módulos", permitido: podeGerenciarModulos },
  { href: "/plano", texto: "Plano", permitido: podeGerenciarPlano },
];

//O administrador da plataforma não tem empresa: o menu dele é só a lista de empresas
const ITENS_DO_ADMINISTRADOR: ItemMenu[] = [{ href: "/admin", texto: "Empresas" }];

//Esconder o menu é só conforto: quem protege de verdade é a API, que responde 403
export function MenuLateral({ perfil }: { perfil?: string }) {
  const caminho = usePathname();
  const administrador = ehAdministrador(perfil);
  const modulos = useModulos(!administrador);

  const visiveis = administrador
    ? ITENS_DO_ADMINISTRADOR
    : ITENS.filter(
        (item) =>
          (!item.permitido || item.permitido(perfil)) &&
          (!item.modulos || modulos.data?.some((m) => item.modulos?.includes(m.modulo) && m.ativo)),
      );

  return (
    <nav className="flex flex-col gap-1">
      {visiveis.map((item) => (
        <Link
          key={item.href}
          href={item.href}
          className={cn(
            "rounded-md px-3 py-2 text-sm hover:bg-muted",
            caminho.startsWith(item.href) && "bg-muted font-medium",
          )}
        >
          {item.texto}
        </Link>
      ))}
    </nav>
  );
}
