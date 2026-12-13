const row = 'flex items-center gap-2';

/** What each mark on the map is, drawn as it is drawn there: nobody has to read a paragraph to tell a client from a prospect. */
export function MapLegend({ market }: { market: boolean }) {
  return <ul aria-label="Legenda do mapa" className="m-0 flex list-none flex-wrap gap-x-5 gap-y-2 border-t border-border p-0 pt-3 text-xs">
    <li className={row}><span aria-hidden="true" className="size-3 rounded-full border-2 border-card bg-primary ring-1 ring-primary" />{market ? 'Nossas empresas' : 'Empresas clientes na cidade'}</li>
    {market && <li className={row}><span aria-hidden="true" className="size-3 rounded-full border border-warning bg-signal" />Para prospectar</li>}
    {market && <li className={row}><span aria-hidden="true" className="size-4 rounded-full border border-primary/60 bg-primary/25" />Mercado da cidade: maior o disco, mais empresas</li>}
    <li className={row}>
      <span aria-hidden="true" className="flex overflow-hidden rounded-sm"><span className="h-3 w-3 bg-primary/15" /><span className="h-3 w-3 bg-primary/28" /><span className="h-3 w-3 bg-primary/42" /><span className="h-3 w-3 bg-primary/58" /></span>
      {market ? 'Estado: mais escuro, mais mercado' : 'Estado: mais escuro, mais clientes'}
    </li>
  </ul>;
}
