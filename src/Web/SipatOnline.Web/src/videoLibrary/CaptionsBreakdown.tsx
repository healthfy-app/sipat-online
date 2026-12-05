import { RotateCcw, Search } from 'lucide-react';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { listVideoCaptions, requestVideoCaptions, type VideoCaptionItem } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatDuration, getErrorMessage } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';

type Filter = 'all' | 'Failed' | 'Ready' | 'Empty' | 'waiting' | 'Disabled';

const statusLabel: Record<VideoCaptionItem['status'], string> = {
  None: 'Aguardando',
  Queued: 'Na fila',
  Running: 'Legendando agora',
  Ready: 'Legendado',
  Disabled: 'Desativada',
  Empty: 'Sem fala',
  Failed: 'Com erro',
};

const statusTone: Record<VideoCaptionItem['status'], string> = {
  None: 'bg-muted text-muted-foreground',
  Queued: 'bg-accent text-primary',
  Running: 'bg-primary text-primary-foreground',
  Ready: 'bg-[#e3f4ea] text-[#0f7a3d]',
  Disabled: 'bg-muted text-muted-foreground',
  Empty: 'bg-muted text-muted-foreground',
  Failed: 'bg-destructive/10 text-destructive',
};

const filters: { key: Filter; label: string; matches: (item: VideoCaptionItem) => boolean }[] = [
  { key: 'all', label: 'Todos', matches: () => true },
  { key: 'Failed', label: 'Com erro', matches: item => item.status === 'Failed' },
  { key: 'Ready', label: 'Legendados', matches: item => item.status === 'Ready' },
  { key: 'waiting', label: 'Aguardando', matches: item => item.status === 'None' || item.status === 'Queued' || item.status === 'Running' },
  { key: 'Empty', label: 'Sem fala', matches: item => item.status === 'Empty' },
  { key: 'Disabled', label: 'Desativadas', matches: item => item.status === 'Disabled' },
];

/** What went wrong, in words for the operation; the raw message stays in the tooltip. */
export function captionErrorText(error: string): string {
  if (/4006|daily free allocation/i.test(error)) return 'Acabou a cota grátis do dia do Workers AI (Cloudflare). Volta a funcionar às 21h, horário de Brasília.';
  const status = /Workers AI respondeu (\d{3})/.exec(error)?.[1];
  if (status === '401' || status === '403') return 'A chave do Workers AI foi recusada (token sem permissão ou expirado).';
  if (status) return `O Workers AI recusou o pedido (código ${status}).`;
  if (/timed out|timeout|tempo/i.test(error)) return 'O Workers AI demorou demais para responder.';
  return error;
}

const when = (value: string | null) => value
  ? new Date(value).toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
  : '';

/**
 * The breakdown of the subtitles queue: every video with its state, its error in words and the way to try again.
 * `refresh` changes when the strip above loads again, so both follow the queue together.
 */
export default function CaptionsBreakdown({ refresh, onAsked }: { refresh: number; onAsked: () => void }) {
  const [items, setItems] = useState<VideoCaptionItem[] | null>(null);
  const [error, setError] = useState('');
  const [filter, setFilter] = useState<Filter>('all');
  const [search, setSearch] = useState('');
  const [busy, setBusy] = useState<string | null>(null);

  const load = useCallback(async () => {
    try { setItems(await listVideoCaptions()); setError(''); } catch (caught) { setError(getErrorMessage(caught)); }
  }, []);
  useEffect(() => { void load(); }, [load, refresh]);

  const counts = useMemo(() => new Map(filters.map(item => [item.key, items?.filter(item.matches).length ?? 0])), [items]);
  const shown = useMemo(() => {
    const matches = filters.find(item => item.key === filter)!.matches;
    const term = search.trim().toLocaleLowerCase('pt-BR');
    return (items ?? []).filter(item => matches(item) && (!term || item.title.toLocaleLowerCase('pt-BR').includes(term)));
  }, [items, filter, search]);
  const failed = useMemo(() => (items ?? []).filter(item => item.status === 'Failed'), [items]);

  async function retry(videos: VideoCaptionItem[]) {
    setBusy(videos.length === 1 ? videos[0].videoId : 'all');
    setError('');
    try {
      for (const video of videos) await requestVideoCaptions(video.videoId);
    } catch (caught) {
      setError(getErrorMessage(caught));
    } finally {
      setBusy(null);
      onAsked();
      await load();
    }
  }

  if (!items) return <p className="m-0 text-sm text-muted-foreground">{error || 'Carregando os vídeos…'}</p>;

  return <div className="grid gap-3">
    <div className="flex flex-wrap items-center gap-2">
      <div className="flex flex-wrap gap-1.5" role="tablist" aria-label="Filtrar vídeos das legendas">
        {filters.map(item => <button aria-selected={filter === item.key} key={item.key} onClick={() => setFilter(item.key)} role="tab" type="button"
          className={cn('inline-flex h-8 cursor-pointer items-center gap-1.5 rounded-full border px-3 text-[0.8125rem] font-semibold transition-colors',
            filter === item.key ? 'border-[#12332c] bg-[#12332c] text-white' : 'border-border bg-card text-[#12332c] hover:border-[#12332c]/40',
            item.key === 'Failed' && filter !== item.key && (counts.get(item.key) ?? 0) > 0 && 'text-destructive')}>
          {item.label}<span className="tabular-nums opacity-70">{counts.get(item.key) ?? 0}</span>
        </button>)}
      </div>
      <div className="relative ml-auto min-w-[12rem] max-sm:w-full">
        <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input aria-label="Buscar vídeo nas legendas" className="h-8 pl-8 text-sm" onChange={event => setSearch(event.target.value)} placeholder="Buscar pelo nome" value={search} />
      </div>
      {filter === 'Failed' && failed.length > 0 && <Button disabled={busy !== null} onClick={() => void retry(failed)} size="sm" variant="outline">
        <RotateCcw /> Tentar todos de novo
      </Button>}
    </div>
    {error && <p className="m-0 text-sm text-destructive" role="alert">{error}</p>}

    {shown.length === 0
      ? <p className="m-0 rounded-xl border border-dashed border-border px-4 py-6 text-center text-sm text-muted-foreground">Nenhum vídeo aqui.</p>
      : <ul className="m-0 grid max-h-[26rem] list-none gap-0 overflow-y-auto rounded-xl border border-border p-0">
        {shown.map(item => <li className="flex items-start gap-3 border-b border-border px-3.5 py-2.5 last:border-b-0 max-sm:flex-wrap" key={item.videoId}>
          <div className="grid min-w-0 flex-1 gap-0.5">
            <span className="truncate text-sm font-semibold text-[#12332c]" title={item.title}>{item.title}</span>
            <span className="text-xs tabular-nums text-muted-foreground">
              {formatDuration(item.durationMilliseconds)}
              {item.updatedAt && ` · ${when(item.updatedAt)}`}
              {item.attempts > 0 && item.status === 'Failed' && ` · ${item.attempts} ${item.attempts === 1 ? 'tentativa' : 'tentativas'}`}
            </span>
            {item.error && item.status === 'Failed' && <span className="text-[0.8125rem] text-destructive" title={item.error}>{captionErrorText(item.error)}</span>}
          </div>
          <span className={cn('shrink-0 rounded-full px-2.5 py-0.5 text-xs font-semibold', statusTone[item.status])}>{statusLabel[item.status]}</span>
          {(item.status === 'Failed' || item.status === 'None') && <Button aria-label={`${item.status === 'Failed' ? 'Tentar de novo' : 'Legendar'} ${item.title}`}
            className="shrink-0" disabled={busy !== null} onClick={() => void retry([item])} size="sm" variant="ghost">
            <RotateCcw /> {item.status === 'Failed' ? 'Tentar de novo' : 'Legendar'}
          </Button>}
        </li>)}
      </ul>}
  </div>;
}
