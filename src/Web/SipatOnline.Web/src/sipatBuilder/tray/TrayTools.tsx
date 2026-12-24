import { CloudUpload, Layers, Search } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import type { TrayShown } from './trayModes';

/** The tools at the end of the list's head: sending a video, the library and the search. */
export default function TrayTools({ current, search, query, canEditThemes, onQuery, onUpload }: {
  current: TrayShown; search: string; query: string; canEditThemes: boolean; onQuery: (query: string) => void; onUpload?: () => void;
}) {
  return (
    <div className="ml-auto flex shrink-0 items-center gap-2">
      {/* sending a video is right here, on top of the list it will join */}
      {onUpload && <Button onClick={onUpload} size="sm" variant="outline"><CloudUpload /> Enviar vídeo</Button>}
      {canEditThemes && <a aria-label="Gerenciar biblioteca" className="grid size-9 place-items-center rounded-md text-muted-foreground hover:bg-accent hover:text-primary" href="/platform/videos" rel="noreferrer" target="_blank" title="Biblioteca de vídeos: marcar os assuntos e as empresas de cada vídeo">
        <Layers aria-hidden="true" className="size-4" />
      </a>}
      <label className={cn('relative', current === 'draws' && 'hidden')}>
        <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input aria-label={search} className="h-9 w-44 pl-8 max-[640px]:w-full" onChange={event => onQuery(event.target.value)}
          placeholder={search} value={query} />
      </label>
    </div>
  );
}
