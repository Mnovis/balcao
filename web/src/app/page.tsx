import { redirect } from "next/navigation";

//A página inicial leva ao painel; quem não entrou é mandado para /entrar pelo proxy
export default function Home() {
  redirect("/clientes");
}
