import { Maximize2, Minus, Plus } from 'lucide-react';

const button = 'grid size-9 cursor-pointer place-items-center border-0 bg-card text-foreground transition-colors duration-150 hover:bg-muted disabled:cursor-default disabled:text-muted-foreground/50 disabled:hover:bg-card';

/** Closer, farther and the whole country, in the corner of the map where the map apps have them. */
export function MapZoom({ closer, farther, onZoom, onWhole }: { closer: boolean; farther: boolean; onZoom: (times: number) => void; onWhole: () => void }) {
  return <div aria-label="Zoom do mapa" className="absolute bottom-2 left-2 grid divide-y divide-border overflow-hidden rounded-md border border-border shadow-card" role="group">
    <button aria-label="Aproximar" className={button} disabled={!closer} onClick={() => onZoom(2)} title="Aproximar" type="button"><Plus aria-hidden="true" className="size-4" /></button>
    <button aria-label="Afastar" className={button} disabled={!farther} onClick={() => onZoom(0.5)} title="Afastar" type="button"><Minus aria-hidden="true" className="size-4" /></button>
    <button aria-label="Ver o Brasil todo" className={button} disabled={!farther} onClick={onWhole} title="Ver o Brasil todo" type="button"><Maximize2 aria-hidden="true" className="size-4" /></button>
  </div>;
}
