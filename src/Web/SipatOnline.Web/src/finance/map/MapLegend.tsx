import { pinShape } from './BrazilMap';
import { sizes } from './gather';

const row = 'flex items-center gap-2';
const upTo = sizes.map((size, index) => ({ ...size, text: index === 0 ? '1' : index === sizes.length - 1 ? `${size.from}+` : `até ${sizes[index + 1].from - 1}` }));

/** What each mark on the map is, drawn as it is drawn there, with what each size of circle stands for. */
export function MapLegend({ market, state }: { market: boolean; state: boolean }) {
  return <div className="grid gap-3 border-t border-border pt-3 text-xs">
    <ul aria-label="Legenda do mapa" className="m-0 flex list-none flex-wrap items-center gap-x-5 gap-y-2 p-0">
      <li className={row}><svg aria-hidden="true" className="h-5 w-4" viewBox="-11 -32 22 33"><path className="fill-primary" d={pinShape} /><circle className="fill-primary-foreground" cy={-21} r={3} /></svg>Nossas empresas</li>
      {market && <li className={`${row} flex-wrap`}>Para prospectar
        <span className="flex flex-wrap items-center gap-x-2 gap-y-1">{upTo.map(size => <span className="flex items-center gap-1 whitespace-nowrap text-muted-foreground" key={size.from}>
          <span aria-hidden="true" className="shrink-0 rounded-full bg-signal" style={{ width: size.radius * 1.3, height: size.radius * 1.3 }} />{size.text}
        </span>)}</span>
      </li>}
      {market && state && <li className={row}><span aria-hidden="true" className="grid size-5 place-items-center rounded-sm bg-primary/50"><span className="size-3 rounded-full bg-card/60" /></span>Mercado da cidade</li>}
      <li className={row}>
        <span aria-hidden="true" className="flex overflow-hidden rounded-sm"><span className="h-3 w-3 bg-primary/15" /><span className="h-3 w-3 bg-primary/28" /><span className="h-3 w-3 bg-primary/42" /><span className="h-3 w-3 bg-primary/58" /></span>
        {market ? 'Mais escuro: mais empresas que precisam de SIPAT por habitante' : 'Mais escuro: mais clientes'}
      </li>
    </ul>
    <p className="m-0 text-muted-foreground"><span className="max-md:hidden">Aproxime com +, dois cliques ou Ctrl e a rolagem; arraste para andar.</span><span className="md:hidden">Use dois dedos para aproximar e andar.</span></p>
  </div>;
}
