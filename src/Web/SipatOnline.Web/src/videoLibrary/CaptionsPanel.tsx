import { Captions, ChevronDown, Languages, Pause, Play } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { getCaptionProgress, setCaptionsPaused, translateMissingCaptions, type CaptionProgress } from '@/api';
import { Button } from '@/components/ui/button';
import { getErrorMessage, pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import CaptionsBreakdown from './CaptionsBreakdown';

/** How often the panel asks again while the queue has work (ms). */
const pollMs = 8000;

/**
 * The subtitles of the library, for the operation: one quiet strip with how many videos already have them, the one
 * being made now and a button to pause the queue. The queue goes one video at a time, slowly; `refresh` changes
 * when a video is put in it from the page, so the strip follows right away.
 */
export default function CaptionsPanel({ refresh }: { refresh: number }) {
  const [progress, setProgress] = useState<CaptionProgress | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  // the breakdown below the strip, video by video; `loads` lets it follow each new read of the queue
  const [open, setOpen] = useState(false);
  const [loads, setLoads] = useState(0);

  const load = useCallback(async () => {
    try { setProgress(await getCaptionProgress()); setError(''); setLoads(value => value + 1); } catch (caught) { setError(getErrorMessage(caught)); }
  }, []);

  useEffect(() => { void load(); }, [load, refresh]);
  const working = !!progress && progress.configured && !progress.paused && (!!progress.currentVideoId || progress.asked > 0 || (progress.autoCaption && progress.waiting > 0) || progress.translations.some(item => item.queued > 0));
  useEffect(() => {
    if (!working) return;
    const timer = window.setInterval(() => { if (!document.hidden) void load(); }, pollMs);
    return () => window.clearInterval(timer);
  }, [working, load]);

  if (!progress) return error ? <p className="m-0 text-sm text-muted-foreground">Legendas: {error}</p> : null;

  const done = progress.captioned + progress.withoutSpeech;
  const percent = progress.total > 0 ? Math.round((done / progress.total) * 100) : 0;
  async function togglePause() {
    if (!progress) return;
    setBusy(true);
    try { setProgress(await setCaptionsPaused(!progress.paused)); } catch (caught) { setError(getErrorMessage(caught)); } finally { setBusy(false); }
  }

  // Spanish first: the one language the library is translated to for now
  const spanish = progress.translations.find(item => item.language === 'es');
  // Libras is made by itself for every captioned video: only its count is shown
  const libras = progress.translations.find(item => item.language === 'libras');
  const toTranslate = Math.max(0, progress.captioned - (spanish ? spanish.ready + spanish.queued : 0));
  async function translate() {
    setBusy(true);
    try { setProgress((await translateMissingCaptions('es')).progress); setError(''); } catch (caught) { setError(getErrorMessage(caught)); } finally { setBusy(false); }
  }

  // Workers AI said "not now": the whole queue waits, and the strip says so and until when
  const held = progress.heldUntil ? new Date(progress.heldUntil) : null;

  const status = !progress.configured
    ? 'Desligadas: falta configurar a chave do Workers AI da Cloudflare.'
    : progress.paused
      ? progress.currentVideoId ? `Pausando: termina "${progress.currentTitle ?? 'o vídeo atual'}" e para.` : 'Pausadas. Nenhum vídeo novo é legendado até você retomar.'
      : held
        ? progress.heldDaily
          ? `Parada: acabou a cota gratuita do dia do Workers AI. Legendas, traduções e dublagens voltam sozinhas ${resumeText(held)}.`
          : `Parada: o Workers AI pediu um tempo. A fila volta sozinha ${resumeText(held)}.`
      : progress.currentVideoId
        ? `${progress.currentLanguage?.startsWith('dub:') ? 'Dublando agora' : progress.currentLanguage ? 'Traduzindo agora' : 'Legendando agora'}: ${progress.currentTitle ?? 'um vídeo'}`
        : progress.asked > 0
          ? `${pluralize(progress.asked, 'vídeo', 'vídeos')} na fila`
          : progress.autoCaption && progress.waiting > 0
            ? 'Legendando a biblioteca aos poucos, um vídeo por vez.'
            : 'Selecione vídeos e use "Legendar" para gerar as legendas.';

  return <section aria-label="Legendas dos vídeos" className="flex flex-wrap items-center gap-x-4 gap-y-3 rounded-2xl border border-[#dfe6e3] bg-card px-4 py-3 shadow-[0_1px_2px_rgb(18_51_44/0.05)]">
    <span className={cn('grid size-10 shrink-0 place-items-center rounded-xl', progress.configured && !progress.paused && !held ? 'bg-accent text-primary' : 'bg-muted text-muted-foreground')}>
      <Captions aria-hidden="true" className="size-5" />
    </span>
    <div className="grid min-w-0 flex-[1_1_16rem] gap-1.5">
      <div className="flex items-baseline gap-2">
        <strong className="text-[0.9375rem] font-extrabold tracking-[-0.01em] text-[#12332c]">Legendas</strong>
        <span className="text-sm tabular-nums text-muted-foreground">
          {done} de {pluralize(progress.total, 'vídeo', 'vídeos')}
          {progress.withoutSpeech > 0 && <span title="Vídeos só com música: não há fala para legendar"> · {progress.withoutSpeech} sem fala</span>}
          {progress.failed > 0 && <span className="text-destructive"> · {progress.failed} com erro</span>}
          {spanish && (spanish.ready > 0 || spanish.queued > 0) && <span> · {spanish.ready} em espanhol{spanish.queued > 0 && ` (${spanish.queued} na fila)`}</span>}
          {libras && (libras.ready > 0 || libras.queued > 0) && <span> · {libras.ready} em Libras{libras.queued > 0 && ` (${libras.queued} na fila)`}</span>}
          {spanish && spanish.failed > 0 && <span className="text-destructive"> · {spanish.failed} traduções com erro</span>}
        </span>
        <span className="ml-auto text-sm font-semibold tabular-nums text-[#12332c]">{percent}%</span>
      </div>
      <div aria-label={`${percent}% dos vídeos com legenda`} aria-valuemax={100} aria-valuemin={0} aria-valuenow={percent}
        className="h-1.5 overflow-hidden rounded-full bg-muted" role="progressbar">
        <div className={cn('h-full rounded-full transition-[width] duration-700 ease-out', progress.paused || held ? 'bg-warning' : 'bg-primary')}
          style={{ width: `${Math.max(percent > 0 ? 2 : 0, percent)}%` }} />
      </div>
      <p aria-live="polite" className="m-0 flex min-w-0 items-center gap-2 text-[0.8125rem] text-muted-foreground">
        {progress.currentVideoId && !progress.paused && <span aria-hidden="true" className="relative flex size-2 shrink-0">
          <span className="absolute inline-flex size-full rounded-full bg-primary/50 motion-safe:animate-ping" />
          <span className="relative inline-flex size-2 rounded-full bg-primary" />
        </span>}
        <span className={cn('min-w-0', held && !progress.paused ? 'font-medium text-warning' : 'truncate')}>{status}</span>
      </p>
    </div>
    <div className="flex gap-2 max-sm:w-full">
      <Button aria-expanded={open} className="max-sm:flex-1" onClick={() => setOpen(value => !value)} size="sm" variant="ghost">
        Detalhes <ChevronDown className={cn('transition-transform duration-200', open && 'rotate-180')} />
      </Button>
      {progress.configured && toTranslate > 0 && <Button className="max-sm:flex-1" disabled={busy} onClick={() => void translate()} size="sm" title="Traduz para espanhol as legendas em português que ainda não têm tradução" variant="outline">
        <Languages /> Traduzir para espanhol
      </Button>}
      {progress.configured && <Button className="max-sm:flex-1" disabled={busy} onClick={() => void togglePause()} size="sm" variant="outline">
        {progress.paused ? <><Play /> Retomar</> : <><Pause /> Pausar</>}
      </Button>}
    </div>
    {open && <div className="basis-full border-t border-[#dfe6e3] pt-3">
      <CaptionsBreakdown onAsked={() => void load()} refresh={loads} />
    </div>}
  </section>;
}

/** When the queue goes on: "às 21:01" today, "amanhã às 21:01", or the date further away. */
function resumeText(at: Date): string {
  const time = at.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  const today = new Date();
  const tomorrow = new Date(today.getFullYear(), today.getMonth(), today.getDate() + 1);
  if (at.toDateString() === today.toDateString()) return `às ${time}`;
  if (at.toDateString() === tomorrow.toDateString()) return `amanhã às ${time}`;
  return `em ${at.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' })} às ${time}`;
}
