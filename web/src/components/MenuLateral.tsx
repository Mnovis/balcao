"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { type NomeModulo, useModulos } from "@/hooks/useModulos";
import { cn } from "@/lib/utils";

type ItemMenu = {
  href: string;
  texto: string;
  modulos?: NomeModulo[]; //some do menu quando todos estes módulos estão desligados
  soDono?: boolean;
};

const ITENS: ItemMenu[] = [
  { href: "/clientes", texto: "Clientes" },
  { href: "/pedidos", texto: "Pedidos", modulos: ["Pedidos"] },
  { href: "/produtos", texto: "Produtos", modulos: ["Pedidos", "Estoque"] },
  { href: "/modulos", texto: "Módulos", soDono: true },
];

//Esconder o menu é só conforto: quem protege de verdade é a API, que responde 403
export function MenuLateral({ perfil }: { perfil?: string }) {
  const caminho = usePathname();
  const modulos = useModulos();

  const visiveis = ITENS.filter(
    (item) =>
      (!item.soDono || perfil === "Dono") &&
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
