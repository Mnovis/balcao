//Regras da tela do plano que dá para testar sem navegador

//Depois de pagar, o Stripe avisa a API em segundos: a tela confere a cada 2 s, por até 30 s
export const INTERVALO_DA_CONFERENCIA_MS = 2000;
export const LIMITE_DA_CONFERENCIA_MS = 30000;

export function continuarConferindo(plano: string | undefined, inicio: number, agora: number): boolean {
  return plano !== "Pro" && agora - inicio < LIMITE_DA_CONFERENCIA_MS;
}

type ModuloDoPlano = { ativo: boolean; bloqueadoPeloPlano: boolean };

//"2 de 2" no Grátis; no Pro (sem limite) não há conta a mostrar
export function usoDosModulos(modulos: ModuloDoPlano[], limite: number | null): string | null {
  if (limite === null) return null;
  return `${modulos.filter((m) => m.ativo).length} de ${limite}`;
}
