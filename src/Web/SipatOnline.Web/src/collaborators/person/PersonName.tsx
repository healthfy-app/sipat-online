/** A person in a list: the name, and under it the login that tells two of the same name apart. */
export function PersonName({ name, login }: { name: string; login?: string }) {
  return (
    <span className="grid min-w-0">
      <strong className="font-semibold [overflow-wrap:anywhere]" data-no-translate>{name}</strong>
      {login && <span className="text-xs text-muted-foreground [overflow-wrap:anywhere]" data-no-translate>{login}</span>}
    </span>
  );
}
