//Espelho das policies da API (classe Politicas), para a tela esconder o que o papel não pode.
//Esconder é só conforto: quem protege de verdade é a API, que responde 403.

export type Perfil = "Dono" | "Gerente" | "Atendente";

//Cadastrar e editar produtos e lançar movimentos. O Atendente só consulta.
export function podeEditarEstoque(perfil?: string): boolean {
  return perfil === "Dono" || perfil === "Gerente";
}

//Cadastrar, editar e desativar os recursos da agenda. Os três papéis marcam horários.
export function podeEditarRecursos(perfil?: string): boolean {
  return perfil === "Dono" || perfil === "Gerente";
}

//Lançar, editar, excluir e dar baixa no financeiro, e cuidar das mensalidades. O Atendente só consulta.
export function podeEditarFinanceiro(perfil?: string): boolean {
  return perfil === "Dono" || perfil === "Gerente";
}

//Ver o painel com os gráficos e exportar os relatórios
export function podeVerRelatorios(perfil?: string): boolean {
  return perfil === "Dono" || perfil === "Gerente";
}

//Convidar pessoas, ver a equipe e remover quem saiu
export function podeGerenciarEquipe(perfil?: string): boolean {
  return perfil === "Dono" || perfil === "Gerente";
}

//Ligar e desligar módulos
export function podeGerenciarModulos(perfil?: string): boolean {
  return perfil === "Dono";
}

//Mesma regra do Perfil.PodeRemover da API: o Dono remove Gerentes e Atendentes,
//o Gerente remove só Atendentes, ninguém remove o Dono (nem alguém do próprio papel)
export function podeRemover(quemRemove: string | undefined, removido: string): boolean {
  if (quemRemove === "Dono") return removido === "Gerente" || removido === "Atendente";
  if (quemRemove === "Gerente") return removido === "Atendente";
  return false;
}

//Ver o plano, assinar o Pro e gerenciar a assinatura
export function podeGerenciarPlano(perfil?: string): boolean {
  return perfil === "Dono";
}

//Quem cuida da plataforma: entra sem empresa e só vê a lista de empresas
export function ehAdministrador(perfil?: string): boolean {
  return perfil === "Administrador";
}
