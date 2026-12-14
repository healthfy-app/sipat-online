import { ChevronLeft, ChevronRight } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { NativeSelect } from '@/components/ui/input';
import { cn } from '@/lib/utils';

/** How many rows a page of a list may have; the server gives up to 100 at a time. */
const pageSizes = [25, 50, 100];
const usual = 100;
const place = 'sipat.list-page-size';

function remembered(): number {
  try {
    const size = Number(localStorage.getItem(place));
    return pageSizes.includes(size) ? size : usual;
  } catch {
    return usual;
  }
}

/** The size of the page of every list: 100 until the person chooses another, and the one they chose in all of them after that. */
export function usePageSize(): [number, (size: number) => void] {
  const [size, setSize] = useState(remembered);
  return [size, next => {
    setSize(next);
    try { localStorage.setItem(place, String(next)); } catch { /* a browser that keeps nothing: the choice lasts while the screen is open */ }
  }];
}

const whole = (value: number) => value.toLocaleString('pt-BR');

/**
 * The foot of every list that comes in pages: which rows these are, how many fit in a page and the way to the others.
 * `page` starts at 0. A change of size goes back to the first page. With everything in the smallest page there is nothing
 * to choose, and only the count stays.
 */
export function Pagination({ label, total, page, size, onPage, onSize, busy = false, note, className }: {
  label: string; total: number; page: number; size: number; onPage: (page: number) => void; onSize: (size: number) => void;
  busy?: boolean; /** Something else to say beside the count. */ note?: ReactNode; className?: string;
}) {
  const pages = Math.max(1, Math.ceil(total / size));
  return (
    <nav aria-label={label} className={cn('flex flex-wrap items-center justify-between gap-x-6 gap-y-3 text-xs text-muted-foreground', className)}>
      <span aria-live="polite" className="tabular-nums">
        <span>{total === 0 ? 'Nenhum resultado' : `Mostrando ${whole(page * size + 1)}–${whole(Math.min(total, (page + 1) * size))} de ${whole(total)}`}</span>
        {note && <> · {note}</>}
      </span>
      {total > pageSizes[0] && (
        <div className="flex flex-wrap items-center gap-x-5 gap-y-2">
          <label className="flex items-center gap-2 whitespace-nowrap">
            Por página
            <NativeSelect className="h-8 min-h-8 w-20 text-xs tabular-nums" onChange={event => { onSize(Number(event.target.value)); onPage(0); }} value={size}>
              {pageSizes.map(option => <option key={option} value={option}>{option}</option>)}
            </NativeSelect>
          </label>
          {pages > 1 && (
            <div className="flex items-center gap-2">
              <Button aria-label="Página anterior" disabled={page === 0 || busy} onClick={() => onPage(page - 1)} size="sm" variant="outline"><ChevronLeft /> Anterior</Button>
              <span className="min-w-24 text-center tabular-nums">{`Página ${whole(page + 1)} de ${whole(pages)}`}</span>
              <Button aria-label="Próxima página" disabled={page >= pages - 1 || busy} onClick={() => onPage(page + 1)} size="sm" variant="outline">Próxima <ChevronRight /></Button>
            </div>
          )}
        </div>
      )}
    </nav>
  );
}
