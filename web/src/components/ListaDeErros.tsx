export function ListaDeErros({ erros }: { erros: string[] }) {
  if (erros.length === 0) return null;

  return (
    <ul role="alert" className="list-disc space-y-1 rounded-md bg-destructive/10 py-2 pr-3 pl-7 text-sm text-destructive">
      {erros.map((erro) => (
        <li key={erro}>{erro}</li>
      ))}
    </ul>
  );
}
