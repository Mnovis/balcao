import { redirect } from "next/navigation";

//O proxy já manda quem entrou para a tela inicial do papel (painel ou clientes) e quem não entrou
//para /entrar. Esta página é só a rede de segurança.
export default function Home() {
  redirect("/clientes");
}
