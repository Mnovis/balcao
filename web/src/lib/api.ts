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
