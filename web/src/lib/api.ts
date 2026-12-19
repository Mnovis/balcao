//A API devolve os erros em dois formatos: 400 com a lista de mensagens da validação,
//e 401/404/409/500 com { mensagem }. Aqui os dois viram uma lista de textos para a tela.
export async function mensagensDeErro(resposta: Response): Promise<string[]> {
  try {
    const corpo: unknown = await resposta.json();

    if (Array.isArray(corpo)) return corpo.map(String);
    if (corpo && typeof corpo === "object" && "mensagem" in corpo) return [String(corpo.mensagem)];
  } catch {
    //corpo vazio ou que não é JSON
  }

  return ["Não foi possível concluir a operação. Tente novamente."];
}

export async function postJson(url: string, dados: unknown): Promise<Response> {
  return fetch(url, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(dados),
  });
}

//Erro com as mensagens da API, para a tela mostrar
export class ErroDaApi extends Error {
  constructor(
    public mensagens: string[],
    public status: number,
  ) {
    super(mensagens.join(" "));
  }
}

//Chama a API pelo repasse do Next. O 401 (login vencido) é tratado no Providers.
export async function chamarApi<T>(url: string, metodo = "GET", dados?: unknown): Promise<T> {
  const resposta = await fetch(url, {
    method: metodo,
    headers: dados === undefined ? undefined : { "Content-Type": "application/json" },
    body: dados === undefined ? undefined : JSON.stringify(dados),
  });

  if (!resposta.ok) {
    throw new ErroDaApi(await mensagensDeErro(resposta), resposta.status);
  }

  return (await resposta.json()) as T;
}

//Mensagens para a tela a partir de qualquer erro: as da API, ou uma genérica se a rede falhou
export function mensagensDoErro(erro: Error): string[] {
  return erro instanceof ErroDaApi ? erro.mensagens : ["Não foi possível falar com o servidor. Tente novamente."];
}
